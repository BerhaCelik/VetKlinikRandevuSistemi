using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class ErisimAnahtari
{
    public int Id { get; set; }

    [Required]
    public string KullaniciId { get; set; } = string.Empty;
    public ApplicationUser? Kullanici { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    // Anahtarın SHA-256 özeti (anahtarın kendisi saklanmaz)
    [Required, StringLength(64)]
    public string AnahtarHash { get; set; } = string.Empty;

    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
    public bool Iptal { get; set; }
}