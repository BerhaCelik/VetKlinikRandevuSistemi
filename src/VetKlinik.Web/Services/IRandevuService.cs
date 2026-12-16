using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public class RandevuTalebi
{
    public int EvcilHayvanId { get; set; }
    public int HizmetId { get; set; }
    public int VeterinerId { get; set; }
    public DateTime Baslangic { get; set; }
}

public record UygunSaatDto(int VeterinerId, string VeterinerAd, List<string> Saatler);

public interface IRandevuService
{
    Task<List<UygunSaatDto>> UygunSaatlerAsync(int hizmetId, DateOnly tarih);
    Task<Sonuc> OlusturAsync(RandevuTalebi talep, KullaniciBilgisi kullanici);
    Task<List<Randevu>> ListeleAsync(KullaniciBilgisi kullanici);
    Task<Randevu?> GetirAsync(int id, KullaniciBilgisi kullanici);
    Task<Sonuc> OnaylaAsync(int id, KullaniciBilgisi kullanici);
    Task<Sonuc> ReddetAsync(int id, KullaniciBilgisi kullanici);
    Task<Sonuc> TamamlaAsync(int id, string? muayeneNotu, KullaniciBilgisi kullanici);
    Task<Sonuc> IptalAsync(int id, KullaniciBilgisi kullanici);
}