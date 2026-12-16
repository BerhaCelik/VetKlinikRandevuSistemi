using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Services;

public interface IAsiService
{
    // Hayvan yoksa veya kullanıcıya ait değilse null döner
    Task<AsiTakvimiDto?> TakvimGetirAsync(int hayvanId, KullaniciBilgisi kullanici);
}

public class AsiService : IAsiService
{
    private readonly AppDbContext _db;

    public AsiService(AppDbContext db) => _db = db;

    public async Task<AsiTakvimiDto?> TakvimGetirAsync(int hayvanId, KullaniciBilgisi kullanici)
    {
        var hayvan = await _db.EvcilHayvanlar.AsNoTracking()
            .SahibineGore(kullanici.Id, kullanici.AdminMi)
            .Where(h => h.Id == hayvanId)
            .Select(h => new { h.Id, h.Ad })
            .FirstOrDefaultAsync();
        if (hayvan is null) return null;

        var kayitlar = await _db.AsiKayitlari.AsNoTracking()
            .Where(a => a.EvcilHayvanId == hayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        // Aynı aşının birden fazla kaydı varsa en güncel olanı esas alınır;
        // eski kaydın "sonraki doz" tarihi tekrar uyarı üretmez.
        var guncelDozlar = kayitlar
            .GroupBy(a => a.AsiAdi.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(a => a.YapildigiTarih).First())
            .Where(a => a.SonrakiDozTarihi != null)
            .ToList();

        static AsiDto Esle(Models.AsiKaydi a) =>
            new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi);

        return new AsiTakvimiDto(
            hayvan.Id,
            hayvan.Ad,
            kayitlar.Select(Esle).ToList(),
            guncelDozlar.Where(a => a.SonrakiDozTarihi >= bugun)
                        .OrderBy(a => a.SonrakiDozTarihi).Select(Esle).ToList(),
            guncelDozlar.Where(a => a.SonrakiDozTarihi < bugun)
                        .OrderBy(a => a.SonrakiDozTarihi).Select(Esle).ToList());
    }
}