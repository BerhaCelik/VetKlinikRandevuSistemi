using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public static class DbSeeder
{
    public const string AdminRolu = "Admin";
    public const string VeterinerRolu = "Veteriner";
    public const string UyeRolu = "Uye";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var rol in new[] { AdminRolu, VeterinerRolu, UyeRolu })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // Ödevde belirtilen admin hesabı (kendi öğrenci numaranı yaz)
        const string adminEposta = "B241210099@sakarya.edu.tr";
        const string adminSifre = "sau";

        var admin = await userManager.FindByEmailAsync(adminEposta);

if (admin is null)
{
    admin = new ApplicationUser
    {
        UserName = adminEposta,
        Email = adminEposta,
        EmailConfirmed = true,
        AdSoyad = "Sistem Yöneticisi"
    };

    var sonuc = await userManager.CreateAsync(admin, adminSifre);
    if (!sonuc.Succeeded)
    {
        var hatalar = string.Join(" | ", sonuc.Errors.Select(e => e.Description));
        throw new InvalidOperationException("Admin kullanıcısı oluşturulamadı: " + hatalar);
    }
}

if (!await userManager.IsInRoleAsync(admin, AdminRolu))
    await userManager.AddToRoleAsync(admin, AdminRolu);
    }
}