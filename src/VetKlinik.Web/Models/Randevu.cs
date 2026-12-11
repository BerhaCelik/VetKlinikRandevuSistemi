using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }

    // Randevu anındaki hizmet bilgisi saklanır
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(2000)]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
}