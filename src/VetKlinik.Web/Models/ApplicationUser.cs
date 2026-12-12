using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Models;

public class ApplicationUser : IdentityUser
{
    public string AdSoyad { get; set; } = string.Empty;
}