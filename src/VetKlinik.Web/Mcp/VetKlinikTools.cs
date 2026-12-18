using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

[McpServerToolType]
public class VetKlinikTools
{
    private static readonly JsonSerializerOptions JsonSecenekleri = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    private readonly IHttpContextAccessor _http;
    private readonly IRandevuService _randevu;
    private readonly IAsiService _asi;
    private readonly AppDbContext _db;

    public VetKlinikTools(IHttpContextAccessor http, IRandevuService randevu, IAsiService asi, AppDbContext db)
    {
        _http = http;
        _randevu = randevu;
        _asi = asi;
        _db = db;
    }

    // MCP'de rol ne olursa olsun yalnızca anahtar sahibinin kendi verisi döner
    private KullaniciBilgisi Kullanici()
    {
        var kullanici = _http.HttpContext?.User;
        if (kullanici?.Identity?.IsAuthenticated != true)
            throw new InvalidOperationException("Kimlik doğrulanamadı.");

        return kullanici.ToKullanici() with { AdminMi = false };
    }

    private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonSecenekleri);

    [McpServerTool(Name = "hizmetleri_listele"),
     Description("Kliniklerin sunduğu hizmetleri (id, ad, klinik, süre dakika, ücret) listeler. " +
                 "uygun_saatler ve randevu_olustur araçları için hizmetId değeri buradan alınır.")]
    public async Task<string> HizmetleriListele()
    {
        var liste = await _db.Hizmetler.AsNoTracking()
            .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, Klinik = h.Klinik!.Ad, h.SureDakika, h.Ucret })
            .ToListAsync();

        return liste.Count == 0 ? "Henüz tanımlı hizmet yok." : Json(liste);
    }

    [McpServerTool(Name = "evcil_hayvanlarim"),
     Description("Kullanıcının kayıtlı evcil hayvanlarını (id, ad, tür, ırk, doğum tarihi, kilo) listeler. " +
                 "randevu_olustur için evcilHayvanId değeri buradan alınır.")]
    public async Task<string> EvcilHayvanlarim()
    {
        var k = Kullanici();
        var liste = await _db.EvcilHayvanlar.AsNoTracking()
            .SahibineGore(k.Id, k.AdminMi)
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo })
            .ToListAsync();

        return liste.Count == 0 ? "Kayıtlı evcil hayvanınız yok." : Json(liste);
    }

    [McpServerTool(Name = "uygun_saatler"),
     Description("Seçilen hizmet için belirtilen günde boş olan veteriner hekimleri ve randevu saatlerini listeler. " +
                 "Hizmet süresi ve mevcut randevular dikkate alınır.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet Id'si (hizmetleri_listele aracından alınır). Örn: 1")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-21")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih biçimi geçersiz. yyyy-MM-dd biçiminde yazın, örn: 2026-12-21.";

        if (gun < DateOnly.FromDateTime(DateTime.Today))
            return "Geçmiş bir tarih için uygun saat sorgulanamaz.";

        var liste = await _randevu.UygunSaatlerAsync(hizmetId, gun);
        return liste.Count == 0
            ? "Bu hizmet için seçilen günde uygun veteriner veya saat bulunamadı."
            : Json(liste);
    }

    [McpServerTool(Name = "asi_takvimi"),
     Description("Kullanıcının evcil hayvanının geçmiş, yaklaşan ve gecikmiş aşılarını döner. " +
                 "Örn: 'Pamuk'un bir sonraki aşısı ne zaman?' sorusu için kullanılır.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return "Evcil hayvanın adını belirtin.";

        var sonuc = await _asi.TakvimGetirAdaGoreAsync(hayvanAdi, Kullanici());
        return sonuc.Count == 0
            ? $"'{hayvanAdi.Trim()}' adında size ait bir evcil hayvan bulunamadı."
            : Json(sonuc);
    }

    [McpServerTool(Name = "randevularim"),
     Description("Kullanıcının randevularını (durum, tarih, hizmet, hekim, ücret) listeler.")]
    public async Task<string> Randevularim()
    {
        var liste = await _randevu.ListeleAsync(Kullanici());
        return liste.Count == 0
            ? "Randevunuz bulunmuyor."
            : Json(liste.Select(RandevuDto.From).ToList());
    }

    [McpServerTool(Name = "randevu_olustur"),
     Description("Seçilen hayvan, hizmet ve veteriner için 'Bekliyor' durumunda randevu oluşturur. " +
                 "Hekim müsait değilse veya saat çakışıyorsa randevu açılmaz ve nedeni açıklanır. " +
                 "Önce uygun_saatler ile boş saati kontrol etmek iyi olur.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan Id'si (evcil_hayvanlarim aracından). Örn: 1")] int evcilHayvanId,
        [Description("Hizmet Id'si (hizmetleri_listele aracından). Örn: 1")] int hizmetId,
        [Description("Veteriner Id'si (uygun_saatler sonucundaki veterinerId). Örn: 1")] int veterinerId,
        [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde. Örn: 2026-12-21 10:00")] string baslangic)
    {
        var bicimler = new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss" };
        if (!DateTime.TryParseExact(baslangic, bicimler, CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            return "Başlangıç zamanı geçersiz. yyyy-MM-dd HH:mm biçiminde yazın, örn: 2026-12-21 10:00.";

        var sonuc = await _randevu.OlusturAsync(new RandevuTalebi
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = zaman
        }, Kullanici());

        return sonuc.Tur switch
        {
            SonucTuru.Basarili =>
                $"Randevu oluşturuldu (Id: {sonuc.KayitId}). Durum: Bekliyor. Admin veya ilgili veteriner onayladığında kesinleşir.",
            SonucTuru.Bulunamadi =>
                "Evcil hayvan bulunamadı veya size ait değil.",
            _ => $"Randevu oluşturulamadı: {sonuc.Mesaj}"
        };
    }
}