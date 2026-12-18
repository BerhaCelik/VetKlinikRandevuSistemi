using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Mcp;

// "Authorization: Bearer <anahtar>" başlığını doğrular
public class ErisimAnahtariHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Sema = "ErisimAnahtari";

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ErisimAnahtariHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        AppDbContext db,
        UserManager<ApplicationUser> userManager) : base(options, logger, encoder)
    {
        _db = db;
        _userManager = userManager;
    }

    public static string Hash(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(baslik) ||
            !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var anahtar = baslik["Bearer ".Length..].Trim();
        if (anahtar.Length == 0) return AuthenticateResult.NoResult();

        var ozet = Hash(anahtar);
        var kayit = await _db.ErisimAnahtarlari.AsNoTracking()
            .Include(a => a.Kullanici)
            .FirstOrDefaultAsync(a => a.AnahtarHash == ozet && !a.Iptal);

        if (kayit?.Kullanici is null)
            return AuthenticateResult.Fail("Geçersiz veya iptal edilmiş erişim anahtarı.");

        var roller = await _userManager.GetRolesAsync(kayit.Kullanici);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kayit.Kullanici.Id),
            new(ClaimTypes.Name, kayit.Kullanici.UserName ?? kayit.Kullanici.Id)
        };
        claims.AddRange(roller.Select(r => new Claim(ClaimTypes.Role, r)));

        var kimlik = new ClaimsIdentity(claims, Sema);
        var bilet = new AuthenticationTicket(new ClaimsPrincipal(kimlik), Sema);
        return AuthenticateResult.Success(bilet);
    }
}