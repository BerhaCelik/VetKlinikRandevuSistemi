using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Veteriner
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required, StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    // Örn: "Küçük hayvan, Cerrahi, Dermatoloji"
    [StringLength(250)]
    public string? UzmanlikAlanlari { get; set; }

    // Identity kullanıcısı ile eşleşme (4. adımda bağlanacak)
    public string? KullaniciId { get; set; }

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}