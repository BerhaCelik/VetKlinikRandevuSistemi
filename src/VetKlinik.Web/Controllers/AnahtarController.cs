using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Mcp;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class AnahtarController : Controller
{
    private const int MaksAktifAnahtar = 5;
    private readonly AppDbContext _db;

    public AnahtarController(AppDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var liste = await _db.ErisimAnahtarlari.AsNoTracking()
            .Where(a => a.KullaniciId == UserId)
            .OrderByDescending(a => a.OlusturmaZamani)
            .ToListAsync();
        return View(liste);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Olustur(string? ad)
    {
        ad = ad?.Trim();
        if (string.IsNullOrEmpty(ad) || ad.Length > 100)
        {
            TempData["Hata"] = "Anahtar için 1-100 karakterlik bir ad giriniz.";
            return RedirectToAction(nameof(Index));
        }

        var aktif = await _db.ErisimAnahtarlari.CountAsync(a => a.KullaniciId == UserId && !a.Iptal);
        if (aktif >= MaksAktifAnahtar)
        {
            TempData["Hata"] = $"En fazla {MaksAktifAnahtar} aktif anahtarınız olabilir. Önce birini iptal edin.";
            return RedirectToAction(nameof(Index));
        }

        // 32 rastgele bayt; yalnızca özeti saklanır, anahtar bu sayfada bir kez gösterilir
        var bayt = RandomNumberGenerator.GetBytes(32);
        var anahtar = "vet_" + Convert.ToBase64String(bayt).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        _db.ErisimAnahtarlari.Add(new ErisimAnahtari
        {
            KullaniciId = UserId,
            Ad = ad,
            AnahtarHash = ErisimAnahtariHandler.Hash(anahtar)
        });
        await _db.SaveChangesAsync();

        ViewBag.Ad = ad;
        return View("Olusturuldu", anahtar);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        // Yalnızca kendi anahtarı iptal edilebilir
        var kayit = await _db.ErisimAnahtarlari.FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == UserId);
        if (kayit is null) return NotFound();

        kayit.Iptal = true;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Anahtar iptal edildi.";
        return RedirectToAction(nameof(Index));
    }
}