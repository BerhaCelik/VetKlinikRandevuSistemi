using System.Security.Claims;
using VetKlinik.Web.Data;

namespace VetKlinik.Web.Services;

// Servisi çağıran kullanıcıyı tanımlar (MVC, API ve MCP aynı yapıyı kullanır)
public record KullaniciBilgisi(string Id, bool AdminMi, bool VeterinerMi);

public enum SonucTuru { Basarili, KuralIhlali, Bulunamadi }

public class Sonuc
{
    public SonucTuru Tur { get; init; }
    public string? Mesaj { get; init; }
    public int? KayitId { get; init; }
    public bool Basarili => Tur == SonucTuru.Basarili;

    public static Sonuc Tamam(int? kayitId = null) => new() { Tur = SonucTuru.Basarili, KayitId = kayitId };
    public static Sonuc Ihlal(string mesaj) => new() { Tur = SonucTuru.KuralIhlali, Mesaj = mesaj };
    // Kayıt yoksa da, kullanıcının erişim yetkisi yoksa da aynı sonuç döner (bilgi sızdırmamak için)
    public static Sonuc Yok() => new() { Tur = SonucTuru.Bulunamadi, Mesaj = "Kayıt bulunamadı." };
}

public static class KullaniciExtensions
{
    public static KullaniciBilgisi ToKullanici(this ClaimsPrincipal u) => new(
        u.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
        u.IsInRole(DbSeeder.AdminRolu),
        u.IsInRole(DbSeeder.VeterinerRolu));
}