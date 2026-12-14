using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = DbSeeder.AdminRolu)]
public class VeterinerController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Include(x => x.Klinik)
            .Include(x => x.Hizmetler)
            .Include(x => x.Musaitlikler)
            .OrderBy(x => x.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // ---------- Create ----------
    public async Task<IActionResult> Create()
    {
        if (!await _db.Klinikler.AnyAsync())
        {
            TempData["Hata"] = "Veteriner eklemek için önce bir klinik tanımlamalısınız.";
            return RedirectToAction("Create", "Klinik");
        }

        var vm = new VeterinerFormViewModel();
        await FormuHazirla(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Email))
            ModelState.AddModelError(nameof(vm.Email), "E-posta zorunludur.");
        if (string.IsNullOrWhiteSpace(vm.Password))
            ModelState.AddModelError(nameof(vm.Password), "Parola zorunludur.");

        var hizmetler = await SecilenHizmetleriGetir(vm);

        if (!ModelState.IsValid)
        {
            await FormuHazirla(vm);
            return View(vm);
        }

        var user = new ApplicationUser
        {
            UserName = vm.Email,
            Email = vm.Email,
            EmailConfirmed = true,
            AdSoyad = vm.AdSoyad
        };

        var sonuc = await _userManager.CreateAsync(user, vm.Password!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await FormuHazirla(vm);
            return View(vm);
        }

        await _userManager.AddToRoleAsync(user, DbSeeder.VeterinerRolu);

        var veteriner = new Veteriner
        {
            KlinikId = vm.KlinikId!.Value,
            AdSoyad = vm.AdSoyad,
            UzmanlikAlanlari = vm.UzmanlikAlanlari,
            KullaniciId = user.Id,
            Hizmetler = hizmetler
        };

        try
        {
            _db.Veterinerler.Add(veteriner);
            await _db.SaveChangesAsync();
        }
        catch
        {
            // Veteriner kaydı olmayan yetim kullanıcı kalmasın
            await _userManager.DeleteAsync(user);
            throw;
        }

        TempData["Basari"] = "Veteriner ve giriş hesabı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Edit ----------
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(x => x.Hizmetler)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (veteriner is null) return NotFound();

        var vm = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            Duzenleme = true,
            KlinikId = veteriner.KlinikId,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlanlari = veteriner.UzmanlikAlanlari,
            SecilenHizmetIds = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        await FormuHazirla(vm, veteriner.KullaniciId);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel vm)
    {
        if (id != vm.Id) return NotFound();

        // Düzenlemede e-posta ve parola değiştirilmez
        ModelState.Remove(nameof(vm.Email));
        ModelState.Remove(nameof(vm.Password));

        var veteriner = await _db.Veterinerler
            .Include(x => x.Hizmetler)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (veteriner is null) return NotFound();

        var hizmetler = await SecilenHizmetleriGetir(vm);

        if (!ModelState.IsValid)
        {
            vm.Duzenleme = true;
            await FormuHazirla(vm, veteriner.KullaniciId);
            return View(vm);
        }

        veteriner.KlinikId = vm.KlinikId!.Value;
        veteriner.AdSoyad = vm.AdSoyad;
        veteriner.UzmanlikAlanlari = vm.UzmanlikAlanlari;

        veteriner.Hizmetler.Clear();
        foreach (var h in hizmetler) veteriner.Hizmetler.Add(h);

        if (veteriner.KullaniciId is not null)
        {
            var user = await _userManager.FindByIdAsync(veteriner.KullaniciId);
            if (user is not null)
            {
                user.AdSoyad = vm.AdSoyad;
                await _userManager.UpdateAsync(user);
            }
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Delete ----------
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();

        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(x => x.Klinik)
            .Include(x => x.Hizmetler)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (veteriner is null) return NotFound();

        return View(veteriner);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner is null) return NotFound();

        if (await _db.Randevular.AnyAsync(x => x.VeterinerId == id))
        {
            TempData["Hata"] = "Bu veterinere ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullaniciId = veteriner.KullaniciId;

        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();

        if (kullaniciId is not null)
        {
            var user = await _userManager.FindByIdAsync(kullaniciId);
            if (user is not null) await _userManager.DeleteAsync(user);
        }

        TempData["Basari"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Müsaitlik ----------
    public async Task<IActionResult> Musaitlik(int? id)
    {
        if (id is null) return NotFound();

        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(x => x.Klinik)
            .Include(x => x.Musaitlikler)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (veteriner is null) return NotFound();

        return View(veteriner);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int id, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        var veteriner = await _db.Veterinerler
            .Include(x => x.Klinik)
            .Include(x => x.Musaitlikler)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (veteriner is null) return NotFound();

        if (bitis <= baslangic)
        {
            TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
        }
        else if (baslangic < veteriner.Klinik!.CalismaBaslangic || bitis > veteriner.Klinik.CalismaBitis)
        {
            TempData["Hata"] = $"Müsaitlik saatleri klinik çalışma saatleri içinde olmalıdır " +
                               $"({veteriner.Klinik.CalismaBaslangic:HH\\:mm} - {veteriner.Klinik.CalismaBitis:HH\\:mm}).";
        }
        else if (veteriner.Musaitlikler.Any(m => m.Gun == gun && baslangic < m.BitisSaati && bitis > m.BaslangicSaati))
        {
            TempData["Hata"] = "Bu aralık, aynı günde tanımlı başka bir müsaitlik ile çakışıyor.";
        }
        else
        {
            veteriner.Musaitlikler.Add(new VeterinerMusaitlik
            {
                Gun = gun,
                BaslangicSaati = baslangic,
                BitisSaati = bitis
            });
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Müsaitlik eklendi.";
        }

        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int musaitlikId)
    {
        var kayit = await _db.VeterinerMusaitlikleri
            .FirstOrDefaultAsync(x => x.Id == musaitlikId && x.VeterinerId == id);
        if (kayit is null) return NotFound();

        _db.VeterinerMusaitlikleri.Remove(kayit);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    // ---------- Yardımcılar ----------
    private async Task FormuHazirla(VeterinerFormViewModel vm, string? kullaniciId = null)
    {
        var klinikler = await _db.Klinikler.AsNoTracking().OrderBy(x => x.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", vm.KlinikId);

        ViewBag.Hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .Include(x => x.Klinik)
            .OrderBy(x => x.Klinik!.Ad).ThenBy(x => x.Ad)
            .ToListAsync();

        if (vm.Duzenleme && kullaniciId is not null)
        {
            var user = await _userManager.FindByIdAsync(kullaniciId);
            vm.Email = user?.Email;
        }
    }

    // Seçilen hizmetlerin gerçekten seçilen kliniğe ait olduğunu sunucuda doğrular
    private async Task<List<Hizmet>> SecilenHizmetleriGetir(VeterinerFormViewModel vm)
    {
        if (vm.KlinikId is null) return new List<Hizmet>();

        if (!await _db.Klinikler.AnyAsync(k => k.Id == vm.KlinikId))
        {
            ModelState.AddModelError(nameof(vm.KlinikId), "Geçerli bir klinik seçiniz.");
            return new List<Hizmet>();
        }

        var idler = vm.SecilenHizmetIds.Distinct().ToList();
        if (idler.Count == 0)
        {
            ModelState.AddModelError(nameof(vm.SecilenHizmetIds), "En az bir hizmet seçiniz.");
            return new List<Hizmet>();
        }

        var hizmetler = await _db.Hizmetler
            .Where(h => idler.Contains(h.Id) && h.KlinikId == vm.KlinikId)
            .ToListAsync();

        if (hizmetler.Count != idler.Count)
            ModelState.AddModelError(nameof(vm.SecilenHizmetIds),
                "Seçilen hizmetler, seçilen kliniğe ait olmalıdır.");

        return hizmetler;
    }
}