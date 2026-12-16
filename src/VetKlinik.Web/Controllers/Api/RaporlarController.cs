using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = DbSeeder.AdminRolu)]
public class RaporlarController : ControllerBase
{
    private readonly AppDbContext _db;

    public RaporlarController(AppDbContext db) => _db = db;

    [HttpGet("hizmet-ozeti")]
    public async Task<ActionResult<List<HizmetOzetDto>>> HizmetOzeti(
        [FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (baslangic is not null && bitis is not null && bitis < baslangic)
            return Problem(title: "Geçersiz istek", detail: "Bitiş tarihi başlangıç tarihinden önce olamaz.",
                           statusCode: StatusCodes.Status400BadRequest);

        // Reddedilen ve iptal edilen randevular rapora girmez
        var sorgu = _db.Randevular.AsNoTracking()
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);

        if (baslangic is { } b)
        {
            var bas = b.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }

        if (bitis is { } e)
        {
            var son = e.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < son);
        }

        // SQLite, decimal alanlarda SUM'ı veritabanında yapamaz. Gerekli sütunlar çekilip
        // gruplama ve toplama bellekte LINQ ile yapılır.
        var satirlar = await sorgu
            .Select(r => new { Hizmet = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        var rapor = satirlar
            .GroupBy(x => x.Hizmet)
            .Select(g => new HizmetOzetDto(
                g.Key,
                g.Count(),
                g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret)))
            .OrderByDescending(x => x.Ciro)
            .ThenBy(x => x.HizmetAdi)
            .ToList();

        return Ok(rapor);
    }
}