using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    // Hayvan sahibinin Identity kullanıcı Id'si (4. adımda ilişkilendirilecek)
    [Required]
    public string SahipId { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Irk { get; set; }

    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500)]
    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}