using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public class RandevuService : IRandevuService
{
    private const int SlotAraligiDakika = 15;
    private readonly AppDbContext _db;

    public RandevuService(AppDbContext db) => _db = db;

    // ---------- Uygun saatler ----------
    public async Task<List<UygunSaatDto>> UygunSaatlerAsync(int hizmetId, DateOnly tarih)
    {
        var sonuc = new List<UygunSaatDto>();
        var simdi = DateTime.Now;
        if (tarih < DateOnly.FromDateTime(simdi)) return sonuc;

        var hizmet = await _db.Hizmetler.AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet?.Klinik is null) return sonuc;

        var veterinerler = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Musaitlikler)
            .Where(v => v.KlinikId == hizmet.KlinikId && v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        if (veterinerler.Count == 0) return sonuc;

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var vetIdler = veterinerler.Select(v => v.Id).ToList();

        var dolu = await _db.Randevular.AsNoTracking()
            .Where(r => vetIdler.Contains(r.VeterinerId)
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var klinik = hizmet.Klinik;

        foreach (var vet in veterinerler)
        {
            var saatler = new SortedSet<DateTime>();

            foreach (var m in vet.Musaitlikler.Where(x => x.Gun == tarih.DayOfWeek))
            {
                // Müsaitlik, klinik çalışma saatleriyle kesiştirilir
                var bas = m.BaslangicSaati > klinik.CalismaBaslangic ? m.BaslangicSaati : klinik.CalismaBaslangic;
                var bit = m.BitisSaati < klinik.CalismaBitis ? m.BitisSaati : klinik.CalismaBitis;

                var aday = tarih.ToDateTime(bas);
                var aralikSonu = tarih.ToDateTime(bit);

                while (aday.AddMinutes(hizmet.SureDakika) <= aralikSonu)
                {
                    var adayBitis = aday.AddMinutes(hizmet.SureDakika);
                    var cakisiyor = dolu.Any(d => d.VeterinerId == vet.Id
                                                  && aday < d.BitisZamani && adayBitis > d.BaslangicZamani);
                    if (aday > simdi && !cakisiyor) saatler.Add(aday);
                    aday = aday.AddMinutes(SlotAraligiDakika);
                }
            }

            if (saatler.Count > 0)
                sonuc.Add(new UygunSaatDto(vet.Id, vet.AdSoyad,
                    saatler.Select(s => s.ToString("HH:mm")).ToList()));
        }

        return sonuc;
    }

    // ---------- Oluşturma ----------
    public async Task<Sonuc> OlusturAsync(RandevuTalebi talep, KullaniciBilgisi kullanici)
    {
        // Hayvan, kullanıcıya ait değilse "bulunamadı" döner
        var hayvan = await _db.EvcilHayvanlar.AsNoTracking()
            .SahibineGore(kullanici.Id, kullanici.AdminMi)
            .FirstOrDefaultAsync(h => h.Id == talep.EvcilHayvanId);
        if (hayvan is null) return Sonuc.Yok();

        var hizmet = await _db.Hizmetler.Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == talep.HizmetId);
        if (hizmet?.Klinik is null) return Sonuc.Ihlal("Seçilen hizmet bulunamadı.");

        var vet = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == talep.VeterinerId);
        if (vet is null) return Sonuc.Ihlal("Seçilen veteriner bulunamadı.");

        if (vet.KlinikId != hizmet.KlinikId)
            return Sonuc.Ihlal("Seçilen veteriner, bu hizmetin verildiği klinikte çalışmıyor.");
        if (vet.Hizmetler.All(h => h.Id != hizmet.Id))
            return Sonuc.Ihlal($"{vet.AdSoyad}, \"{hizmet.Ad}\" hizmetini vermiyor.");

        var b = talep.Baslangic;
        var baslangic = new DateTime(b.Year, b.Month, b.Day, b.Hour, b.Minute, 0);
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        if (baslangic <= DateTime.Now)
            return Sonuc.Ihlal("Geçmiş bir zamana randevu alınamaz.");
        if (bitis.Date != baslangic.Date)
            return Sonuc.Ihlal("Randevu gün sonunu aşamaz.");

        var baslangicSaati = TimeOnly.FromDateTime(baslangic);
        var bitisSaati = TimeOnly.FromDateTime(bitis);
        var kBas = hizmet.Klinik.CalismaBaslangic.ToString("HH:mm");
        var kBit = hizmet.Klinik.CalismaBitis.ToString("HH:mm");

        if (baslangicSaati < hizmet.Klinik.CalismaBaslangic || bitisSaati > hizmet.Klinik.CalismaBitis)
            return Sonuc.Ihlal($"Randevu klinik çalışma saatleri ({kBas} - {kBit}) dışında kalıyor. " +
                               $"Hizmet süresi {hizmet.SureDakika} dk olduğu için bitiş saati {bitisSaati:HH:mm} olur.");

        var musait = vet.Musaitlikler.Any(m => m.Gun == baslangic.DayOfWeek
                                               && m.BaslangicSaati <= baslangicSaati
                                               && m.BitisSaati >= bitisSaati);
        if (!musait)
            return Sonuc.Ihlal($"{vet.AdSoyad}, seçilen gün ve saat aralığında ({baslangicSaati:HH:mm} - {bitisSaati:HH:mm}) müsait değil.");

        // İki zaman aralığı, başlangıç < diğerinin bitişi VE bitiş > diğerinin başlangıcı ise çakışır
        var vetCakisma = await _db.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == vet.Id
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && r.BaslangicZamani < bitis && r.BitisZamani > baslangic)
            .OrderBy(r => r.BaslangicZamani)
            .FirstOrDefaultAsync();
        if (vetCakisma is not null)
            return Sonuc.Ihlal($"{vet.AdSoyad}'in {vetCakisma.BaslangicZamani:HH:mm} - {vetCakisma.BitisZamani:HH:mm} " +
                               $"arasında başka bir randevusu var. Hizmet süresi ({hizmet.SureDakika} dk) bu randevuyla çakışıyor.");

        var hayvanCakisma = await _db.Randevular.AsNoTracking()
            .AnyAsync(r => r.EvcilHayvanId == hayvan.Id
                           && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                           && r.BaslangicZamani < bitis && r.BitisZamani > baslangic);
        if (hayvanCakisma)
            return Sonuc.Ihlal($"{hayvan.Ad} için bu saat aralığında zaten başka bir randevu var.");

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = vet.Id,
            BaslangicZamani = baslangic,
            BitisZamani = bitis,
            SureDakika = hizmet.SureDakika,   // randevu anındaki değerler saklanır
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return Sonuc.Tamam(randevu.Id);
    }

    // ---------- Listeleme ----------
    public async Task<List<Randevu>> ListeleAsync(KullaniciBilgisi kullanici)
    {
        var sorgu = await GorunurAsync(kullanici);
        return await sorgu.AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public async Task<Randevu?> GetirAsync(int id, KullaniciBilgisi kullanici)
    {
        var sorgu = await GorunurAsync(kullanici);
        return await sorgu.AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    // ---------- Durum değişiklikleri ----------
    public async Task<Sonuc> OnaylaAsync(int id, KullaniciBilgisi kullanici)
    {
        if (!kullanici.AdminMi && !kullanici.VeterinerMi) return Sonuc.Yok();
        var r = await TakipliGetirAsync(id, kullanici);
        if (r is null) return Sonuc.Yok();

        if (r.Durum != RandevuDurumu.Bekliyor)
            return Sonuc.Ihlal("Yalnızca \"Bekliyor\" durumundaki randevular onaylanabilir.");
        if (r.BaslangicZamani <= DateTime.Now)
            return Sonuc.Ihlal("Zamanı geçmiş randevu onaylanamaz, reddedebilirsiniz.");

        r.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync();
        return Sonuc.Tamam(r.Id);
    }

    public async Task<Sonuc> ReddetAsync(int id, KullaniciBilgisi kullanici)
    {
        if (!kullanici.AdminMi && !kullanici.VeterinerMi) return Sonuc.Yok();
        var r = await TakipliGetirAsync(id, kullanici);
        if (r is null) return Sonuc.Yok();

        if (r.Durum != RandevuDurumu.Bekliyor)
            return Sonuc.Ihlal("Yalnızca \"Bekliyor\" durumundaki randevular reddedilebilir.");

        r.Durum = RandevuDurumu.Reddedildi;
        await _db.SaveChangesAsync();
        return Sonuc.Tamam(r.Id);
    }

    public async Task<Sonuc> TamamlaAsync(int id, string? muayeneNotu, KullaniciBilgisi kullanici)
    {
        if (!kullanici.AdminMi && !kullanici.VeterinerMi) return Sonuc.Yok();
        var r = await TakipliGetirAsync(id, kullanici);
        if (r is null) return Sonuc.Yok();

        if (r.Durum != RandevuDurumu.Onaylandi && r.Durum != RandevuDurumu.Tamamlandi)
            return Sonuc.Ihlal("Yalnızca onaylanmış randevular tamamlanabilir.");

        var not = muayeneNotu?.Trim();
        if (not is { Length: > 2000 })
            return Sonuc.Ihlal("Muayene notu en fazla 2000 karakter olabilir.");

        r.Durum = RandevuDurumu.Tamamlandi;
        r.MuayeneNotu = string.IsNullOrEmpty(not) ? null : not;
        await _db.SaveChangesAsync();
        return Sonuc.Tamam(r.Id);
    }

    public async Task<Sonuc> IptalAsync(int id, KullaniciBilgisi kullanici)
    {
        // Veteriner iptal edemez, o reddetme yetkisini kullanır
        if (kullanici.VeterinerMi && !kullanici.AdminMi) return Sonuc.Yok();
        var r = await TakipliGetirAsync(id, kullanici);
        if (r is null) return Sonuc.Yok();

        if (r.Durum != RandevuDurumu.Bekliyor && r.Durum != RandevuDurumu.Onaylandi)
            return Sonuc.Ihlal("Bu randevu iptal edilemez.");
        if (r.BaslangicZamani <= DateTime.Now)
            return Sonuc.Ihlal("Zamanı geçmiş randevu iptal edilemez.");

        r.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return Sonuc.Tamam(r.Id);
    }

    // ---------- Yardımcılar ----------

    // Kullanıcının görebileceği randevular: admin hepsi, veteriner kendi hastaları, üye kendi hayvanlarının
    private async Task<IQueryable<Randevu>> GorunurAsync(KullaniciBilgisi k)
    {
        var sorgu = _db.Randevular.AsQueryable();
        if (k.AdminMi) return sorgu;

        if (k.VeterinerMi)
        {
            var vetId = await _db.Veterinerler
                .Where(v => v.KullaniciId == k.Id)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();
            return sorgu.Where(r => r.VeterinerId == vetId);
        }

        return sorgu.Where(r => r.EvcilHayvan!.SahipId == k.Id);
    }

    private async Task<Randevu?> TakipliGetirAsync(int id, KullaniciBilgisi k)
    {
        var sorgu = await GorunurAsync(k);
        return await sorgu.FirstOrDefaultAsync(r => r.Id == id);
    }
}