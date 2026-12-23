using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MizanHukuk.Web.Configuration;

namespace MizanHukuk.Web.Security;

/// <summary>Büro paneli için iki oturum türü: tam giriş ve "şifre doğru, kod bekleniyor" ara durumu.</summary>
public static class AdminAuthenticationSchemes
{
    public const string Admin = "Admin";

    /// <summary>Şifre doğrulandı, iki aşamalı doğrulama kodu bekleniyor (5 dakika geçerli).</summary>
    public const string PendingTwoFactor = "AdminPendingTwoFactor";
}

/// <summary>
/// Büro paneli girişi.
/// 1) Kullanıcı adı + şifre: şifre hiçbir yerde düz metin tutulmaz; yalnızca PBKDF2 özeti saklanır.
/// 2) İki aşamalı doğrulama (açıksa): telefondaki doğrulama uygulamasının 6 haneli kodu; her kod bir kez kullanılabilir.
/// Ayarlar eksik veya hatalıysa giriş tamamen kapalı kalır (güvenli varsayılan).
/// Oturum çerezi, şifre/anahtar özetinden türeyen bir "damga" taşır: şifre veya 2FA anahtarı değiştirildiğinde
/// açık olan tüm oturumlar (çalınmış bir çerez dahil) geçersiz olur.
/// </summary>
public sealed class AdminAuthenticator(IOptions<AdminOptions> options, TimeProvider timeProvider)
{
    /// <summary>PasswordHasher yalnızca tür parametresi ister; kullanıcı nesnesinin içeriğini kullanmaz.</summary>
    public sealed class AdminAccount;

    private static readonly PasswordHasher<AdminAccount> Hasher = new();
    private static readonly AdminAccount Account = new();

    // Kullanıcı adı yanlış olsa da aynı sürede cevap verilsin diye karşılaştırılan sahte özet.
    private static readonly string DummyHash = Hasher.HashPassword(Account, Guid.NewGuid().ToString());

    // ASP.NET Core Identity şifre özeti biçimi (sürüm 3): Base64 metin, ilk bayt 0x01.
    private const byte IdentityV3FormatMarker = 0x01;
    private const int MinimumHashBytes = 1 + 4 + 4 + 4 + 16 + 32; // biçim + algoritma + tekrar + tuz uzunluğu + tuz + özet
    private const int MinimumTotpSecretBytes = 16;

    private const string SecurityStampClaim = "admin_stamp";
    private const string IssuedAtClaim = "admin_issued";

    // Şifreyi ele geçirmiş biri kodu çok sayıda IP adresinden tahmin etmeye çalışırsa: IP'den bağımsız olarak
    // 15 dakikada en fazla 10 hatalı kod; sınır aşılınca o süre boyunca hiçbir kod kabul edilmez.
    private const int MaxFailedCodesPerWindow = 10;
    private static readonly TimeSpan FailedCodeWindow = TimeSpan.FromMinutes(15);
    private DateTimeOffset _failedCodeWindowStart = DateTimeOffset.MinValue;
    private int _failedCodes;

    // Aynı kodun ikinci kez kullanılmasını (yakalanıp tekrar gönderilmesini) önlemek için son kullanılan zaman adımı.
    private readonly Lock _replayLock = new();
    private long _lastUsedTimeStep = -1;

    private AdminOptions Admin => options.Value;

    /// <summary>Geçerli bir şifre özeti ayarlanmış mı? Boş veya yanlış biçimdeyse kimse giriş yapamaz.</summary>
    public bool IsConfigured => IsValidHash(Admin.PasswordHash) && !HasInvalidTotpSecret && !IsMissingRequiredTwoFactor;

    public bool IsTwoFactorEnabled => TryReadTotpSecret(out _);

    private bool HasInvalidTotpSecret => !string.IsNullOrWhiteSpace(Admin.TotpSecret) && !IsTwoFactorEnabled;

    private bool IsMissingRequiredTwoFactor => Admin.RequireTwoFactor && string.IsNullOrWhiteSpace(Admin.TotpSecret);

    /// <summary>Ayarlarda bir sorun varsa açılışta log'a yazılacak açıklama.</summary>
    public string? ConfigurationProblem
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Admin.PasswordHash) && !IsValidHash(Admin.PasswordHash))
                return "Admin:PasswordHash geçerli bir şifre özeti değil (şifrenin kendisi yazılmış olabilir). " +
                       "Özeti 'dotnet run --project src/MizanHukuk.Web -- hash-password' komutuyla üretin. Bu düzeltilene kadar panele giriş kapalıdır.";
            if (HasInvalidTotpSecret)
                return "Admin:TotpSecret geçerli bir iki aşamalı doğrulama anahtarı değil. " +
                       "Anahtarı 'dotnet run --project src/MizanHukuk.Web -- setup-2fa' komutuyla üretin. Bu düzeltilene kadar panele giriş kapalıdır.";
            if (IsValidHash(Admin.PasswordHash) && IsMissingRequiredTwoFactor)
                return "İki aşamalı doğrulama zorunlu (Admin:RequireTwoFactor) ama Admin:TotpSecret ayarlanmamış. " +
                       "Anahtarı 'dotnet run --project src/MizanHukuk.Web -- setup-2fa' komutuyla üretin. Bu düzeltilene kadar panele giriş kapalıdır.";
            return null;
        }
    }

    public static string HashPassword(string password) => Hasher.HashPassword(Account, password);

    /// <summary>1. adım: kullanıcı adı ve şifre.</summary>
    public bool VerifyCredentials(string? username, string? password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)) return false;

        var usernameMatches = FixedTimeEquals(username, Admin.Username);
        var storedHash = IsConfigured ? Admin.PasswordHash : DummyHash;
        var passwordMatches = Hasher.VerifyHashedPassword(Account, storedHash, password) != PasswordVerificationResult.Failed;

        return IsConfigured && usernameMatches && passwordMatches;
    }

    /// <summary>2. adım: doğrulama uygulamasındaki 6 haneli kod. Aynı kod ikinci kez kabul edilmez.</summary>
    public bool VerifyTwoFactorCode(string? code)
    {
        if (!TryReadTotpSecret(out var secret)) return false;
        var now = timeProvider.GetUtcNow();

        lock (_replayLock)
        {
            if (now - _failedCodeWindowStart >= FailedCodeWindow) (_failedCodeWindowStart, _failedCodes) = (now, 0);
            if (_failedCodes >= MaxFailedCodesPerWindow) return false; // geçici kilit: doğru kod da kabul edilmez

            if (!Totp.TryVerify(secret, code, now, out var timeStep) || timeStep <= _lastUsedTimeStep)
            {
                _failedCodes++;
                return false;
            }
            _lastUsedTimeStep = timeStep;
            return true;
        }
    }

    /// <summary>Çok sayıda hatalı kod nedeniyle doğrulama geçici olarak kilitli mi?</summary>
    public bool IsTwoFactorLocked
    {
        get
        {
            lock (_replayLock)
                return timeProvider.GetUtcNow() - _failedCodeWindowStart < FailedCodeWindow && _failedCodes >= MaxFailedCodesPerWindow;
        }
    }

    public ClaimsPrincipal CreatePrincipal(string authenticationScheme) =>
        new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, Admin.Username),
            new Claim(SecurityStampClaim, CurrentSecurityStamp()),
            new Claim(IssuedAtClaim, timeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)),
        ], authenticationScheme));

    /// <summary>
    /// Her istekte çerezdeki oturum kontrol edilir: şifre/2FA anahtarı değişmemiş ve oturum en fazla
    /// <see cref="AdminOptions.MaxSessionHours"/> saat önce açılmış olmalı.
    /// </summary>
    public bool IsSessionValid(ClaimsPrincipal? principal)
    {
        if (!IsConfigured || principal is null) return false;

        var stamp = principal.FindFirstValue(SecurityStampClaim);
        if (stamp is null || !FixedTimeEquals(stamp, CurrentSecurityStamp())) return false;

        if (!long.TryParse(principal.FindFirstValue(IssuedAtClaim), out var issuedAt)) return false;
        var age = timeProvider.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(issuedAt);
        return age >= TimeSpan.FromMinutes(-5) && age <= TimeSpan.FromHours(Admin.MaxSessionHours);
    }

    private string CurrentSecurityStamp() =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes($"{Admin.Username}|{Admin.PasswordHash}|{Admin.TotpSecret}")), 0, 16);

    private bool TryReadTotpSecret(out byte[] secret) =>
        Totp.TryFromBase32(Admin.TotpSecret, out secret) && secret.Length >= MinimumTotpSecretBytes;

    private static bool IsValidHash(string? hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) return false;
        var buffer = new byte[hash.Length];
        return Convert.TryFromBase64String(hash, buffer, out var length)
            && length >= MinimumHashBytes
            && buffer[0] == IdentityV3FormatMarker;
    }

    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(left)), SHA256.HashData(Encoding.UTF8.GetBytes(right)));
}
