using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Dtos;

public record VeterinerDto(
    int Id,
    string AdSoyad,
    string? UzmanlikAlanlari,
    int KlinikId,
    string KlinikAd,
    List<string> Hizmetler);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

public record AsiTakvimiDto(
    int HayvanId,
    string HayvanAdi,
    List<AsiDto> Gecmis,
    List<AsiDto> Yaklasan,
    List<AsiDto> Gecikmis);

public record HizmetOzetDto(string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public record RandevuDto(
    int Id,
    int EvcilHayvanId,
    string HayvanAdi,
    int HizmetId,
    string HizmetAdi,
    int VeterinerId,
    string VeterinerAdi,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    string Durum,
    string? MuayeneNotu)
{
    public static RandevuDto From(Randevu r) => new(
        r.Id,
        r.EvcilHayvanId, r.EvcilHayvan?.Ad ?? string.Empty,
        r.HizmetId, r.Hizmet?.Ad ?? string.Empty,
        r.VeterinerId, r.Veteriner?.AdSoyad ?? string.Empty,
        r.BaslangicZamani, r.BitisZamani,
        r.SureDakika, r.Ucret,
        r.Durum.ToString(), r.MuayeneNotu);
}

public class RandevuOlusturIstegi
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan Id'si giriniz.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet Id'si giriniz.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner Id'si giriniz.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }
}