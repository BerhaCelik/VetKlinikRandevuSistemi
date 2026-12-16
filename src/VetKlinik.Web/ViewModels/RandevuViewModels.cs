using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels;

public class RandevuFormViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Listeden bir veteriner ve saat seçiniz.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Listeden bir saat seçiniz.")]
    public TimeOnly? Saat { get; set; }
}

public class RandevuTamamlaViewModel
{
    public int Id { get; set; }

    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    public string? HayvanAdi { get; set; }
    public string? HizmetAdi { get; set; }
    public string? Zaman { get; set; }
}