using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using System.Globalization;

namespace VetKlinik.Web.Services;

public interface IAsiService
{
    // Hayvan yoksa veya kullanıcıya ait değilse null döner
    Task<AsiTakvimiDto?> TakvimGetirAsync(int hayvanId, KullaniciBilgisi kullanici);

	// Hayvanı adıyla arar (yalnızca kullanıcının erişebildiği hayvanlar arasında)
	Task<List<AsiTakvimiDto>> TakvimGetirAdaGoreAsync(string hayvanAdi, KullaniciBilgisi kullanici);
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

	public async Task<List<AsiTakvimiDto>> TakvimGetirAdaGoreAsync(string hayvanAdi, KullaniciBilgisi kullanici)
	{
		var tr = new CultureInfo("tr-TR");
		var aranan = hayvanAdi.Trim();

		var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
			.SahibineGore(kullanici.Id, kullanici.AdminMi)
			.Select(h => new { h.Id, h.Ad })
			.ToListAsync();

		// Türkçe büyük/küçük harf kuralına uygun karşılaştırma (İ/ı) bellekte yapılır
		var idler = hayvanlar
			.Where(h => string.Compare(h.Ad.Trim(), aranan, tr, CompareOptions.IgnoreCase) == 0)
			.Select(h => h.Id)
			.ToList();

		var sonuc = new List<AsiTakvimiDto>();
		foreach (var id in idler)
		{
			var takvim = await TakvimGetirAsync(id, kullanici);
			if (takvim is not null) sonuc.Add(takvim);
		}
		return sonuc;
	}
}