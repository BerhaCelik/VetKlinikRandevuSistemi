using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Hizmet
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Aciklama { get; set; }

    [Range(5, 480)]
    public int SureDakika { get; set; }

    [Range(0, 100000)]
    public decimal Ucret { get; set; }

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}