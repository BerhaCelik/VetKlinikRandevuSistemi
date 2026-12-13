using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = DbSeeder.AdminRolu)]
public class KlinikController : Controller
{
    private readonly AppDbContext _db;

    public KlinikController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var klinikler = await _db.Klinikler
            .AsNoTracking()
            .Include(x => x.Hizmetler)
            .Include(x => x.Veterinerler)
            .OrderBy(x => x.Ad)
            .ToListAsync();
        return View(klinikler);
    }

    public IActionResult Create() => View(new Klinik());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Adres,Telefon,CalismaBaslangic,CalismaBitis")] Klinik klinik)
    {
        SaatleriDogrula(klinik);
        if (!ModelState.IsValid) return View(klinik);

        _db.Klinikler.Add(klinik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik is null) return NotFound();
        return View(klinik);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Ad,Adres,Telefon,CalismaBaslangic,CalismaBitis")] Klinik klinik)
    {
        if (id != klinik.Id) return NotFound();

        SaatleriDogrula(klinik);
        if (!ModelState.IsValid) return View(klinik);

        if (!await _db.Klinikler.AnyAsync(x => x.Id == id)) return NotFound();

        _db.Update(klinik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();

        var klinik = await _db.Klinikler
            .AsNoTracking()
            .Include(x => x.Hizmetler)
            .Include(x => x.Veterinerler)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (klinik is null) return NotFound();
        return View(klinik);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await _db.Klinikler
            .Include(x => x.Hizmetler)
            .Include(x => x.Veterinerler)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (klinik is null) return NotFound();

        if (klinik.Hizmetler.Any() || klinik.Veterinerler.Any())
        {
            TempData["Hata"] = "Hizmeti veya veterineri olan klinik silinemez. Önce bunları silin.";
            return RedirectToAction(nameof(Index));
        }

        _db.Klinikler.Remove(klinik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void SaatleriDogrula(Klinik klinik)
    {
        if (klinik.CalismaBitis <= klinik.CalismaBaslangic)
            ModelState.AddModelError(nameof(Klinik.CalismaBitis),
                "Kapanış saati açılış saatinden sonra olmalıdır.");
    }
}