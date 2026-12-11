using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [StringLength(20)]
    public string? Telefon { get; set; }

    public TimeOnly CalismaBaslangic { get; set; } = new TimeOnly(9, 0);
    public TimeOnly CalismaBitis { get; set; } = new TimeOnly(18, 0);

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}