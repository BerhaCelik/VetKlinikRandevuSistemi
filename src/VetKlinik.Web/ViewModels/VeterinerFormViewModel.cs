using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels;

public class VeterinerFormViewModel
{
    public int Id { get; set; }
    public bool Duzenleme { get; set; }

    [Required(ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(250)]
    [Display(Name = "Uzmanlık Alanları")]
    public string? UzmanlikAlanlari { get; set; }

    // Yalnızca yeni kayıtta kullanılır (giriş hesabı için)
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "E-posta (giriş hesabı)")]
    public string? Email { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string? Password { get; set; }

    public List<int> SecilenHizmetIds { get; set; } = new();
}