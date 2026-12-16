using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private const string UyeRolleri = $"{DbSeeder.UyeRolu},{DbSeeder.AdminRolu}";
    private const string YoneticiRolleri = $"{DbSeeder.AdminRolu},{DbSeeder.VeterinerRolu}";

    private readonly IRandevuService _service;
    private readonly AppDbContext _db;

    public RandevuController(IRandevuService service, AppDbContext db)
    {
        _service = service;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _service.ListeleAsync(User.ToKullanici());
        return View(liste);
    }

    // ---------- Randevu alma ----------
    [Authorize(Roles = UyeRolleri)]
    public async Task<IActionResult> Create()
    {
        var vm = new RandevuFormViewModel();
        if (!await FormuHazirla())
        {
            TempData["Hata"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "EvcilHayvan");
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = UyeRolleri)]
    public async Task<IActionResult> Create(RandevuFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            var talep = new RandevuTalebi
            {
                EvcilHayvanId = vm.EvcilHayvanId!.Value,
                HizmetId = vm.HizmetId!.Value,
                VeterinerId = vm.VeterinerId!.Value,
                Baslangic = vm.Tarih!.Value.ToDateTime(vm.Saat!.Value)
            };

            var sonuc = await _service.OlusturAsync(talep, User.ToKullanici());
            if (sonuc.Tur == SonucTuru.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı, onay bekliyor.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
        }

        await FormuHazirla();
        return View(vm);
    }

    // Uygun saatleri JSON olarak döner (formdaki jQuery çağırır)
    [HttpGet]
    [Authorize(Roles = UyeRolleri)]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
        => Json(await _service.UygunSaatlerAsync(hizmetId, tarih));

    // ---------- Durum işlemleri ----------
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = YoneticiRolleri)]
    public async Task<IActionResult> Onayla(int id)
        => SonucaGore(await _service.OnaylaAsync(id, User.ToKullanici()), "Randevu onaylandı.");

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = YoneticiRolleri)]
    public async Task<IActionResult> Reddet(int id)
        => SonucaGore(await _service.ReddetAsync(id, User.ToKullanici()), "Randevu reddedildi.");

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = UyeRolleri)]
    public async Task<IActionResult> Iptal(int id)
        => SonucaGore(await _service.IptalAsync(id, User.ToKullanici()), "Randevu iptal edildi.");

    [Authorize(Roles = YoneticiRolleri)]
    public async Task<IActionResult> Tamamla(int id)
    {
        var r = await _service.GetirAsync(id, User.ToKullanici());
        if (r is null) return NotFound();

        if (r.Durum != RandevuDurumu.Onaylandi && r.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Yalnızca onaylanmış randevular için muayene notu girilebilir.";
            return RedirectToAction(nameof(Index));
        }

        return View(TamamlaVm(r));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = YoneticiRolleri)]
    public async Task<IActionResult> Tamamla(RandevuTamamlaViewModel vm)
    {
        var kullanici = User.ToKullanici();

        if (!ModelState.IsValid)
        {
            var r = await _service.GetirAsync(vm.Id, kullanici);
            if (r is null) return NotFound();
            var dolu = TamamlaVm(r);
            dolu.MuayeneNotu = vm.MuayeneNotu;
            return View(dolu);
        }

        return SonucaGore(await _service.TamamlaAsync(vm.Id, vm.MuayeneNotu, kullanici),
            "Randevu tamamlandı ve muayene notu kaydedildi.");
    }

    // ---------- Yardımcılar ----------
    private IActionResult SonucaGore(Sonuc sonuc, string basariMesaji)
    {
        if (sonuc.Tur == SonucTuru.Bulunamadi) return NotFound();

        if (sonuc.Basarili) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = sonuc.Mesaj;

        return RedirectToAction(nameof(Index));
    }

    private static RandevuTamamlaViewModel TamamlaVm(Randevu r) => new()
    {
        Id = r.Id,
        MuayeneNotu = r.MuayeneNotu,
        HayvanAdi = r.EvcilHayvan?.Ad,
        HizmetAdi = r.Hizmet?.Ad,
        Zaman = $"{r.BaslangicZamani:dd.MM.yyyy HH:mm} - {r.BitisZamani:HH:mm}"
    };

    // Formdaki açılır listeleri doldurur; kullanıcının hiç hayvanı yoksa false döner
    private async Task<bool> FormuHazirla()
    {
        var kullanici = User.ToKullanici();

        var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
            .SahibineGore(kullanici.Id, kullanici.AdminMi)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        ViewBag.Hayvanlar = hayvanlar
            .Select(h => new SelectListItem(h.Ad + " (" + h.Tur + ")", h.Id.ToString()))
            .ToList();

        var hizmetler = await _db.Hizmetler.AsNoTracking()
            .Include(h => h.Klinik)
            .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .ToListAsync();
        ViewBag.Hizmetler = hizmetler
            .Select(h => new SelectListItem(
                $"{h.Klinik!.Ad} - {h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} ₺)", h.Id.ToString()))
            .ToList();

        return hayvanlar.Count > 0;
    }
}