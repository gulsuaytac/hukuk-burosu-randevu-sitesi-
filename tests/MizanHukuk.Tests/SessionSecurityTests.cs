using System.Security.Claims;
using Microsoft.Extensions.Options;
using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Security;

namespace MizanHukuk.Tests;

/// <summary>Panel oturumunun güvenliği: zorunlu 2FA, oturum damgası, en uzun oturum süresi, toplu kod denemesine kilit.</summary>
public sealed class SessionSecurityTests
{
    private sealed class MovableTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static readonly byte[] Secret = Totp.GenerateSecret();
    private static readonly string PasswordHash = AdminAuthenticator.HashPassword("dogru-sifre-123");
    private readonly MovableTime _time = new(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));

    private AdminAuthenticator Authenticator(string? passwordHash = null, string? totpSecret = null, bool requireTwoFactor = true) => new(
        Options.Create(new AdminOptions
        {
            Username = "admin",
            PasswordHash = passwordHash ?? PasswordHash,
            TotpSecret = totpSecret ?? Totp.ToBase32(Secret),
            RequireTwoFactor = requireTwoFactor,
            MaxSessionHours = 12,
        }),
        _time);

    [Fact]
    public void Iki_asamali_dogrulama_zorunluyken_anahtar_yoksa_giris_kapalidir()
    {
        var authenticator = Authenticator(totpSecret: "");

        Assert.False(authenticator.IsConfigured);
        Assert.False(authenticator.VerifyCredentials("admin", "dogru-sifre-123"));
        Assert.NotNull(authenticator.ConfigurationProblem);
    }

    [Fact]
    public void Gecerli_oturum_kabul_edilir()
    {
        var authenticator = Authenticator();
        var principal = authenticator.CreatePrincipal(AdminAuthenticationSchemes.Admin);

        Assert.True(authenticator.IsSessionValid(principal));
    }

    [Fact]
    public void Sifre_veya_anahtar_degisince_eski_oturumlar_gecersiz_olur()
    {
        var principal = Authenticator().CreatePrincipal(AdminAuthenticationSchemes.Admin);

        Assert.False(Authenticator(passwordHash: AdminAuthenticator.HashPassword("yeni-sifre-456")).IsSessionValid(principal));
        Assert.False(Authenticator(totpSecret: Totp.ToBase32(Totp.GenerateSecret())).IsSessionValid(principal));
    }

    [Fact]
    public void Oturum_en_fazla_12_saat_acik_kalir()
    {
        var authenticator = Authenticator();
        var principal = authenticator.CreatePrincipal(AdminAuthenticationSchemes.Admin);

        _time.Now += TimeSpan.FromHours(11);
        Assert.True(authenticator.IsSessionValid(principal));
        _time.Now += TimeSpan.FromHours(2);
        Assert.False(authenticator.IsSessionValid(principal));
    }

    [Fact]
    public void Damgasi_olmayan_eski_bicim_cerez_kabul_edilmez()
    {
        var oldStyle = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin")], AdminAuthenticationSchemes.Admin));

        Assert.False(Authenticator().IsSessionValid(oldStyle));
    }

    [Fact]
    public void Cok_sayida_hatali_koddan_sonra_dogru_kod_da_15_dakika_reddedilir()
    {
        var authenticator = Authenticator();
        for (var i = 0; i < 10; i++) Assert.False(authenticator.VerifyTwoFactorCode("000000"));

        var correct = Totp.ComputeCode(Secret, Totp.TimeStep(_time.Now));
        Assert.True(authenticator.IsTwoFactorLocked);
        Assert.False(authenticator.VerifyTwoFactorCode(correct));

        _time.Now += TimeSpan.FromMinutes(16);
        Assert.False(authenticator.IsTwoFactorLocked);
        Assert.True(authenticator.VerifyTwoFactorCode(Totp.ComputeCode(Secret, Totp.TimeStep(_time.Now))));
    }
}
