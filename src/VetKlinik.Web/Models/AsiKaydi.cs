using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required, StringLength(100)]
    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
}