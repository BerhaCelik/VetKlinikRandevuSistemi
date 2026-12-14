using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = $"{DbSeeder.UyeRolu},{DbSeeder.AdminRolu}")]
public class AsiController : Controller
{
    private readonly AppDbContext _db;

    public AsiController(AppDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => User.IsInRole(DbSeeder.AdminRolu);

    private Task<EvcilHayvan?> HayvanGetir(int id) =>
        _db.EvcilHayvanlar.AsNoTracking()
            .SahibineGore(UserId, AdminMi)
            .FirstOrDefaultAsync(h => h.Id == id);

    private Task<AsiKaydi?> AsiGetir(int id)
    {
        var uid = UserId;
        var admin = AdminMi;
        return _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => a.Id == id && (admin || a.EvcilHayvan!.SahipId == uid))
            .FirstOrDefaultAsync();
    }

    public async Task<IActionResult> Index(int hayvanId)
    {
        var hayvan = await HayvanGetir(hayvanId);
        if (hayvan is null) return NotFound();

        ViewBag.Hayvan = hayvan;
        var kayitlar = await _db.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == hayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();
        return View(kayitlar);
    }

    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await HayvanGetir(hayvanId);
        if (hayvan is null) return NotFound();

        ViewBag.Hayvan = hayvan;
        return View(new AsiKaydi
        {
            EvcilHayvanId = hayvanId,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
    {
        var hayvan = await HayvanGetir(asi.EvcilHayvanId);
        if (hayvan is null) return NotFound(); // başkasının hayvanına aşı eklenemez

        TarihleriDogrula(asi);
        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = hayvan;
            return View(asi);
        }

        _db.AsiKayitlari.Add(asi);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = asi.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var asi = await AsiGetir(id.Value);
        if (asi is null) return NotFound();

        ViewBag.Hayvan = asi.EvcilHayvan;
        return View(asi);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi model)
    {
        if (id != model.Id) return NotFound();

        var asi = await AsiGetir(id);
        if (asi is null) return NotFound();

        TarihleriDogrula(model);
        if (!ModelState.IsValid)
        {
            model.EvcilHayvanId = asi.EvcilHayvanId;
            ViewBag.Hayvan = asi.EvcilHayvan;
            return View(model);
        }

        // Aşının hangi hayvana ait olduğu formdan değiştirilemez
        asi.AsiAdi = model.AsiAdi;
        asi.YapildigiTarih = model.YapildigiTarih;
        asi.SonrakiDozTarihi = model.SonrakiDozTarihi;

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = asi.EvcilHayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await AsiGetir(id);
        if (asi is null) return NotFound();

        var hayvanId = asi.EvcilHayvanId;
        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { hayvanId });
    }

    private void TarihleriDogrula(AsiKaydi asi)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (asi.YapildigiTarih > bugun)
            ModelState.AddModelError(nameof(AsiKaydi.YapildigiTarih), "Yapıldığı tarih gelecekte olamaz.");

        if (asi.SonrakiDozTarihi is { } sonraki && sonraki <= asi.YapildigiTarih)
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi),
                "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
    }
}