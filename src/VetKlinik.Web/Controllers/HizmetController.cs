using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = DbSeeder.AdminRolu)]
public class HizmetController : Controller
{
    private readonly AppDbContext _db;

    public HizmetController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .Include(x => x.Klinik)
            .OrderBy(x => x.Klinik!.Ad)
            .ThenBy(x => x.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    public async Task<IActionResult> Create()
    {
        if (!await _db.Klinikler.AnyAsync())
        {
            TempData["Hata"] = "Hizmet eklemek için önce bir klinik tanımlamalısınız.";
            return RedirectToAction("Create", "Klinik");
        }

        await KlinikleriYukle();
        return View(new Hizmet { SureDakika = 30 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("KlinikId,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (!await _db.Klinikler.AnyAsync(x => x.Id == hizmet.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçiniz.");

        if (!ModelState.IsValid)
        {
            await KlinikleriYukle(hizmet.KlinikId);
            return View(hizmet);
        }

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();

        await KlinikleriYukle(hizmet.KlinikId);
        return View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,KlinikId,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (id != hizmet.Id) return NotFound();

        if (!await _db.Klinikler.AnyAsync(x => x.Id == hizmet.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçiniz.");

        if (!ModelState.IsValid)
        {
            await KlinikleriYukle(hizmet.KlinikId);
            return View(hizmet);
        }

        if (!await _db.Hizmetler.AnyAsync(x => x.Id == id)) return NotFound();

        _db.Update(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();

        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .Include(x => x.Klinik)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (hizmet is null) return NotFound();
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();

        if (await _db.Randevular.AnyAsync(x => x.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikleriYukle(int? seciliId = null)
    {
        var klinikler = await _db.Klinikler.AsNoTracking().OrderBy(x => x.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliId);
    }
}