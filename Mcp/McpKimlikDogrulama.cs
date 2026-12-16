using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Mcp;

// mcp istemcisi "Authorization: Bearer <anahtar>" başlığıyla geliyor, anahtar hangi kullanıcıya aitse o kullanıcı olarak giriş yapılıyor
public class McpKimlikDogrulama(
    IOptionsMonitor<AuthenticationSchemeOptions> secenekler,
    ILoggerFactory logger,
    UrlEncoder encoder,
    ApplicationDbContext db,
    IUserClaimsPrincipalFactory<Kullanici> principalFabrikasi)
    : AuthenticationHandler<AuthenticationSchemeOptions>(secenekler, logger, encoder)
{
    public const string SemaAdi = "McpAnahtari";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var anahtar = baslik["Bearer ".Length..].Trim();
        if (string.IsNullOrEmpty(anahtar))
            return AuthenticateResult.Fail("Anahtar boş.");

        var ozet = McpAnahtari.Ozetle(anahtar);
        var kullanici = await db.Users.FirstOrDefaultAsync(k => k.McpAnahtarOzeti == ozet);
        if (kullanici == null)
            return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");

        // rolleri de içeren normal identity kimliği oluşturuluyor, servislerdeki yetki kontrolleri aynen çalışıyor
        var principal = await principalFabrikasi.CreateAsync(kullanici);
        var kimlik = new ClaimsIdentity(principal.Claims, SemaAdi);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), SemaAdi));
    }
}
