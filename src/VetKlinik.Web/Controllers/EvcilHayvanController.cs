using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = $"{DbSeeder.UyeRolu},{DbSeeder.AdminRolu}")]
public class EvcilHayvanController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksFotoBoyutu = 2 * 1024 * 1024; // 2 MB

    public EvcilHayvanController(AppDbContext db, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => User.IsInRole(DbSeeder.AdminRolu);
    private IQueryable<EvcilHayvan> Hayvanlar => _db.EvcilHayvanlar.SahibineGore(UserId, AdminMi);

    public async Task<IActionResult> Index()
    {
        var liste = await Hayvanlar
            .AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        if (AdminMi)
        {
            var idler = liste.Select(h => h.SahipId).Distinct().ToList();
            ViewBag.Sahipler = await _db.Users.AsNoTracking()
                .Where(u => idler.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.AdSoyad);
        }

        return View(liste);
    }

    public async Task<IActionResult> Create()
    {
        await SahipleriYukle();
        return View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("SahipId,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? foto)
    {
        // Üye ise sahip her zaman oturumdaki kullanıcıdır, formdaki değer yok sayılır
        if (!AdminMi) hayvan.SahipId = UserId;
        ModelState.Remove(nameof(EvcilHayvan.SahipId));

        if (AdminMi)
        {
            var sahip = string.IsNullOrEmpty(hayvan.SahipId)
                ? null : await _userManager.FindByIdAsync(hayvan.SahipId);
            if (sahip is null || !await _userManager.IsInRoleAsync(sahip, DbSeeder.UyeRolu))
                ModelState.AddModelError(nameof(EvcilHayvan.SahipId), "Geçerli bir hayvan sahibi seçiniz.");
        }

        AlanlariDogrula(hayvan, foto);

        if (!ModelState.IsValid)
        {
            await SahipleriYukle(hayvan.SahipId);
            return View(hayvan);
        }

        if (foto is { Length: > 0 })
            hayvan.FotografYolu = await FotoKaydet(foto);

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var hayvan = await Hayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound(); // başkasının kaydı da 404 döner

        return View(hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan model, IFormFile? foto)
    {
        if (id != model.Id) return NotFound();

        // Kaydı sahiplik filtresiyle yüklüyoruz: başkasının kaydı burada elenir
        var hayvan = await Hayvanlar.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();

        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        AlanlariDogrula(model, foto);

        if (!ModelState.IsValid)
        {
            model.SahipId = hayvan.SahipId;
            model.FotografYolu = hayvan.FotografYolu;
            return View(model);
        }

        // SahipId formdan alınmaz, yalnızca izinli alanlar güncellenir
        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        if (foto is { Length: > 0 })
        {
            FotoSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotoKaydet(foto);
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await Hayvanlar.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = "Randevu kaydı olan hayvan silinemez.";
            return RedirectToAction(nameof(Index));
        }

        FotoSil(hayvan.FotografYolu);
        _db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları zincirleme silinir
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------
    private async Task SahipleriYukle(string? seciliId = null)
    {
        if (!AdminMi) return;
        var uyeler = (await _userManager.GetUsersInRoleAsync(DbSeeder.UyeRolu))
            .OrderBy(u => u.AdSoyad)
            .Select(u => new { u.Id, Gorunen = $"{u.AdSoyad} ({u.Email})" });
        ViewBag.Sahipler = new SelectList(uyeler, "Id", "Gorunen", seciliId);
    }

    private void AlanlariDogrula(EvcilHayvan hayvan, IFormFile? foto)
    {
        if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        if (foto is { Length: > 0 })
        {
            var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError("foto", "Yalnızca .jpg, .png veya .webp yüklenebilir.");
            else if (foto.Length > MaksFotoBoyutu)
                ModelState.AddModelError("foto", "Fotoğraf en fazla 2 MB olabilir.");
        }
    }

    private async Task<string> FotoKaydet(IFormFile foto)
    {
        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        // Kullanıcının dosya adı kullanılmaz, rastgele ad üretilir
        var ad = Guid.NewGuid().ToString("N") + Path.GetExtension(foto.FileName).ToLowerInvariant();
        await using var akis = new FileStream(Path.Combine(klasor, ad), FileMode.Create);
        await foto.CopyToAsync(akis);
        return "/uploads/hayvanlar/" + ad;
    }

    private void FotoSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tamYol = Path.Combine(_env.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol)) System.IO.File.Delete(tamYol);
    }
}