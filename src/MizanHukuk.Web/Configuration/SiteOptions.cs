using System.Globalization;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Web.Configuration;

/// <summary>appsettings.json → "Firm"</summary>
public sealed class FirmOptions
{
    public const string Section = "Firm";

    /// <summary>Büronun tam adı: sayfa başlıkları, e-postalar, KVKK metni.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Logoda büyük harflerle yazan ad, örn. "ÖRNEK".</summary>
    public string BrandName { get; set; } = string.Empty;

    /// <summary>Logoda adın altındaki küçük satır, örn. "Hukuk Bürosu".</summary>
    public string BrandTagline { get; set; } = string.Empty;

    /// <summary>KVKK aydınlatma metninde veri sorumlusu olarak yazılan kişi veya unvan.</summary>
    public string DataControllerName { get; set; } = string.Empty;

    /// <summary>Sitede ve arama sonuçlarında görünen avukat adı.</summary>
    public string LawyerName { get; set; } = string.Empty;

    /// <summary>
    /// Sitenin yayındaki tam adresi, örn. "https://example.com". Boşsa gelen isteğin adresi kullanılır.
    /// Site bir vekil sunucunun arkasındaysa doldurulmalıdır (sitemap, Open Graph ve canonical bağlantıları için).
    /// </summary>
    public string WebsiteUrl { get; set; } = string.Empty;

    public string PhoneDisplay { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    /// <summary>Yeni randevu bildirimlerinin gideceği adres. Boşsa <see cref="Email"/> kullanılır.</summary>
    public string NotificationEmail
    {
        get => string.IsNullOrWhiteSpace(_notificationEmail) ? Email : _notificationEmail;
        set => _notificationEmail = value;
    }
    private string _notificationEmail = string.Empty;

    /// <summary>Büro adresi. Boş bırakılırsa sitede ve e-postalarda adres satırı gösterilmez.</summary>
    public string Address { get; set; } = string.Empty;

    public bool HasAddress => !string.IsNullOrWhiteSpace(Address);

    /// <summary>
    /// Avukat fotoğrafının wwwroot içindeki yolu, örn. "/img/avukat.jpg". Boşsa veya dosya yoksa baş harfler gösterilir.
    /// Fotoğrafı hazırlamak için: tools/prepare-lawyer-photo.ps1
    /// </summary>
    public string LawyerPhoto { get; set; } = string.Empty;

    /// <summary>Danışana verilen referans kodunun öneki, örn. "OHB" → OHB-1020-0930.</summary>
    public string ReferencePrefix { get; set; } = "OHB";
}

/// <summary>appsettings.json → "Booking". Metin değerleri domain'in <see cref="BookingRules"/> nesnesine çevrilir.</summary>
public sealed class BookingOptions
{
    public const string Section = "Booking";

    public string DayStart { get; set; } = "09:00";
    public string DayEnd { get; set; } = "20:00";
    public int SlotMinutes { get; set; } = 30;
    public int BookingWindowBusinessDays { get; set; } = 12;

    /// <summary>Randevu kayıtları, randevu tarihinden bu kadar ay sonra otomatik silinir (KVKK saklama süresi).</summary>
    public int RetentionMonths { get; set; } = 12;
    public List<BreakOption> Breaks { get; set; } = [];
    public Dictionary<string, string> ClosedDays { get; set; } = [];
    public Dictionary<string, HalfDayOption> HalfDays { get; set; } = [];

    public string HoursText => $"{DayStart} – {DayEnd}";
    public string DurationText => $"{SlotMinutes} dakika";
    public string RetentionText => RetentionMonths % 12 == 0 ? $"{RetentionMonths / 12} yıl" : $"{RetentionMonths} ay";

    public BookingRules ToRules() => new()
    {
        DayStart = ParseTime(DayStart),
        DayEnd = ParseTime(DayEnd),
        SlotDuration = TimeSpan.FromMinutes(SlotMinutes),
        BookingWindowBusinessDays = BookingWindowBusinessDays,
        Breaks = Breaks.Select(pause => new TimeRange(ParseTime(pause.From), ParseTime(pause.To))).ToList(),
        ClosedDays = ClosedDays.ToDictionary(entry => ParseDate(entry.Key), entry => entry.Value),
        HalfDays = HalfDays.ToDictionary(entry => ParseDate(entry.Key), entry => new HalfDay(ParseTime(entry.Value.ClosesAt), entry.Value.Note)),
    };

    private static TimeOnly ParseTime(string value) => TimeOnly.ParseExact(value, "HH:mm", CultureInfo.InvariantCulture);
    private static DateOnly ParseDate(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public sealed class BreakOption
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
}

public sealed class HalfDayOption
{
    public string ClosesAt { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}

/// <summary>appsettings.json → "PracticeAreas"</summary>
public sealed class PracticeAreaOptions
{
    public const string Section = "PracticeAreas";

    public List<PracticeAreaItem> Items { get; set; } = [];
}

public sealed class PracticeAreaItem
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
}

public enum AnalyticsProvider
{
    None,
    Plausible,
    Umami,
}

/// <summary>
/// appsettings.json → "Analytics". Çerezsiz, kişisel veri saklamayan ziyaret istatistiği (Plausible veya Umami).
/// Provider "None" ya da SiteId boşsa sayfaya hiçbir betik eklenmez.
/// </summary>
public sealed class AnalyticsOptions
{
    public const string Section = "Analytics";

    public AnalyticsProvider Provider { get; set; } = AnalyticsProvider.None;

    /// <summary>Plausible'da sitenin alan adı (ör. "example.com"), Umami'de "Website ID".</summary>
    public string SiteId { get; set; } = string.Empty;

    /// <summary>Boşsa sağlayıcının varsayılan adresi kullanılır. Kendi sunucunuza kurduğunuz Umami için doldurun.</summary>
    public string ScriptUrl { get; set; } = string.Empty;

    /// <summary>Hizmetin adı; KVKK metninde gösterilir.</summary>
    public string ProviderDisplayName => Provider switch
    {
        AnalyticsProvider.Plausible => "Plausible Analytics",
        AnalyticsProvider.Umami => "Umami",
        _ => string.Empty,
    };

    public bool IsEnabled => Provider != AnalyticsProvider.None && !string.IsNullOrWhiteSpace(SiteId);

    public string EffectiveScriptUrl => !string.IsNullOrWhiteSpace(ScriptUrl) ? ScriptUrl : Provider switch
    {
        AnalyticsProvider.Plausible => "https://plausible.io/js/script.js",
        AnalyticsProvider.Umami => "https://cloud.umami.is/script.js",
        _ => string.Empty,
    };

    /// <summary>Betiğin yüklendiği adres (İçerik Güvenliği Politikası → script-src).</summary>
    public string? Origin => IsEnabled ? new Uri(EffectiveScriptUrl).GetLeftPart(UriPartial.Authority) : null;

    /// <summary>
    /// Ziyaret verisinin gönderildiği adres (İçerik Güvenliği Politikası → connect-src).
    /// Umami Cloud betiği cloud.umami.is'ten yüklenir ama veriyi gateway.umami.is'e gönderir.
    /// </summary>
    public string? CollectOrigin => !IsEnabled ? null
        : Provider == AnalyticsProvider.Umami && string.IsNullOrWhiteSpace(ScriptUrl) ? "https://gateway.umami.is"
        : Origin;
}

/// <summary>
/// appsettings.json → "Admin". Şifrenin kendisi değil, <c>hash-password</c> komutuyla üretilen özeti yazılır
/// (docs/KURULUM.md → "Büro paneli şifresi"). Yayında özeti ortam değişkeni olarak verin: Admin__PasswordHash.
/// </summary>
public sealed class AdminOptions
{
    public const string Section = "Admin";

    public string Username { get; set; } = "admin";
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// İki aşamalı doğrulama anahtarı (Base32). "setup-2fa" komutuyla üretilir. Boşsa yalnızca şifre sorulur.
    /// Yayında ortam değişkeni olarak verin: Admin__TotpSecret.
    /// </summary>
    public string TotpSecret { get; set; } = string.Empty;

    /// <summary>
    /// true ise iki aşamalı doğrulama zorunludur: TotpSecret boşsa panele hiç giriş yapılamaz.
    /// appsettings.json'da açıktır; yayında şifre tek başına yeterli değildir.
    /// </summary>
    public bool RequireTwoFactor { get; set; }

    /// <summary>Panel oturumu, işlem yapılsa bile en fazla bu kadar saat açık kalır; sonra yeniden giriş istenir.</summary>
    public int MaxSessionHours { get; set; } = 12;
}
