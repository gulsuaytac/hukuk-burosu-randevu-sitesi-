using System.Text;
using Microsoft.Extensions.Options;
using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Security;

namespace MizanHukuk.Tests;

public sealed class TwoFactorTests
{
    // RFC 6238 Ek B'deki resmî test anahtarı ("12345678901234567890", SHA-1).
    private static readonly byte[] RfcSecret = Encoding.ASCII.GetBytes("12345678901234567890");

    [Theory]
    [InlineData(59, "94287082")]
    [InlineData(1111111109, "07081804")]
    [InlineData(1111111111, "14050471")]
    [InlineData(1234567890, "89005924")]
    [InlineData(2000000000, "69279037")]
    public void Kod_hesaplamasi_RFC_6238_test_degerleriyle_ayni(long unixSeconds, string expected8Digits)
    {
        var step = Totp.TimeStep(DateTimeOffset.FromUnixTimeSeconds(unixSeconds));

        Assert.Equal(expected8Digits, Totp.ComputeCode(RfcSecret, step, digits: 8));
    }

    [Fact]
    public void Base32_donusumu_kayipsizdir()
    {
        var secret = Totp.GenerateSecret();

        Assert.True(Totp.TryFromBase32(Totp.ToBase32(secret), out var decoded));
        Assert.Equal(secret, decoded);
        Assert.False(Totp.TryFromBase32("geçersiz!", out _));
    }

    [Fact]
    public void Telefon_saatindeki_30_saniyelik_fark_tolere_edilir_daha_fazlasi_edilmez()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var step = Totp.TimeStep(now);

        Assert.True(Totp.TryVerify(RfcSecret, Totp.ComputeCode(RfcSecret, step - 1), now, out _));
        Assert.True(Totp.TryVerify(RfcSecret, Totp.ComputeCode(RfcSecret, step + 1), now, out _));
        Assert.False(Totp.TryVerify(RfcSecret, Totp.ComputeCode(RfcSecret, step - 3), now, out _));
        Assert.False(Totp.TryVerify(RfcSecret, "12345", now, out _));
        Assert.False(Totp.TryVerify(RfcSecret, "abcdef", now, out _));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static AdminAuthenticator Authenticator(string totpSecret, TimeProvider time) => new(
        Options.Create(new AdminOptions
        {
            Username = "admin",
            PasswordHash = AdminAuthenticator.HashPassword("dogru-sifre-123"),
            TotpSecret = totpSecret,
        }),
        time);

    [Fact]
    public void Dogru_kod_kabul_edilir_ayni_kod_ikinci_kez_kabul_edilmez()
    {
        var secret = Totp.GenerateSecret();
        var time = new FixedTimeProvider(DateTimeOffset.UtcNow);
        var authenticator = Authenticator(Totp.ToBase32(secret), time);
        var code = Totp.ComputeCode(secret, Totp.TimeStep(time.Now));

        Assert.True(authenticator.IsTwoFactorEnabled);
        Assert.True(authenticator.VerifyTwoFactorCode(code));
        Assert.False(authenticator.VerifyTwoFactorCode(code)); // yakalanan kod tekrar kullanılamaz

        time.Now = time.Now.Add(Totp.Period);
        Assert.True(authenticator.VerifyTwoFactorCode(Totp.ComputeCode(secret, Totp.TimeStep(time.Now))));
    }

    [Fact]
    public void Yanlis_kod_reddedilir()
    {
        var secret = Totp.GenerateSecret();
        var time = new FixedTimeProvider(DateTimeOffset.UtcNow);
        var authenticator = Authenticator(Totp.ToBase32(secret), time);
        var correct = Totp.ComputeCode(secret, Totp.TimeStep(time.Now));
        var wrong = correct == "000000" ? "111111" : "000000";

        Assert.False(authenticator.VerifyTwoFactorCode(wrong));
    }

    [Fact]
    public void Anahtar_ayarlanmamissa_iki_asamali_dogrulama_kapalidir()
    {
        var authenticator = Authenticator("", TimeProvider.System);

        Assert.False(authenticator.IsTwoFactorEnabled);
        Assert.True(authenticator.IsConfigured);
        Assert.False(authenticator.VerifyTwoFactorCode("123456"));
    }

    [Fact]
    public void Hatali_anahtar_yazilmissa_giris_tamamen_kapanir()
    {
        var authenticator = Authenticator("bu-bir-anahtar-degil!", TimeProvider.System);

        Assert.False(authenticator.IsConfigured);
        Assert.NotNull(authenticator.ConfigurationProblem);
        Assert.False(authenticator.VerifyCredentials("admin", "dogru-sifre-123")); // şifre doğru olsa da giriş yok
    }
}
