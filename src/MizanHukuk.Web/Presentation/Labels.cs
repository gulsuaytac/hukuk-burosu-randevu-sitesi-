using System.Globalization;
using MizanHukuk.Application.Booking;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Web.Configuration;

namespace MizanHukuk.Web.Presentation;

/// <summary>Kod değerlerinin ziyaretçiye gösterilen Türkçe karşılıkları.</summary>
public static class Labels
{
    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static readonly IReadOnlyDictionary<MeetingType, string> MeetingTypeNames =
        new Dictionary<MeetingType, string>
        {
            [MeetingType.Office] = "Büroda yüz yüze",
            [MeetingType.Video] = "Video görüşme",
            [MeetingType.Phone] = "Telefon",
        };

    /// <summary>Görüşme şeklinin altındaki kısa açıklama. Büro adresi henüz yayında değilse onayda bildirileceği söylenir.</summary>
    public static string MeetingTypeHint(MeetingType type, FirmOptions firm) => type switch
    {
        MeetingType.Office => firm.HasAddress ? "Büromuzda" : "Adres, randevu onayında bildirilir",
        MeetingType.Video => "Bağlantı e-postayla gelir",
        MeetingType.Phone => "Belirtilen saatte ararız",
        _ => string.Empty,
    };

    public static readonly IReadOnlyDictionary<AppointmentStatus, string> Statuses =
        new Dictionary<AppointmentStatus, string>
        {
            [AppointmentStatus.Pending] = "Onay bekliyor",
            [AppointmentStatus.Confirmed] = "Onaylandı",
            [AppointmentStatus.Cancelled] = "İptal edildi",
        };

    // Sözlükte olmayan bir değer (ör. dışarıdan gönderilmiş geçersiz sayı) sayfayı çökertmesin.
    public static string MeetingTypeName(MeetingType type) => MeetingTypeNames.GetValueOrDefault(type, "—");

    public static string StatusName(AppointmentStatus status) => Statuses.GetValueOrDefault(status, "—");

    public static string StatusCssClass(AppointmentStatus status) => $"status-{status.ToString().ToLowerInvariant()}";

    public static string BookingErrorMessage(BookingError error) => error switch
    {
        BookingError.PracticeAreaRequired => "Görüşme konusunu seçin.",
        BookingError.MeetingTypeInvalid => "Görüşme şeklini seçin.",
        BookingError.InputTooLong => "Girdiğiniz bilgilerden biri çok uzun. Açıklama en fazla 1200 karakter olabilir.",
        BookingError.SlotRequired => "Bir gün ve saat seçin.",
        BookingError.SlotUnavailable => "Seçtiğiniz saat randevuya açık değil. Lütfen başka bir saat seçin.",
        BookingError.SlotTaken => "Bu saat az önce başka biri tarafından alındı. Lütfen başka bir saat seçin.",
        BookingError.NameRequired => "Ad soyad alanını doldurun.",
        BookingError.PhoneInvalid => "Telefon numaranızı alan koduyla birlikte yazın (en az 10 rakam).",
        BookingError.EmailInvalid => "Geçerli bir e-posta adresi yazın.",
        BookingError.ConsentRequired => "Devam etmek için KVKK aydınlatma metnini onaylayın.",
        _ => "Talebiniz kaydedilemedi. Lütfen tekrar deneyin.",
    };

    /// <summary>Örn. "20 Ekim Salı"</summary>
    public static string LongDate(DateOnly date) => date.ToString("d MMMM dddd", Turkish);

    public static string ShortWeekday(DateOnly date) => date.ToString("ddd", Turkish);

    public static string ShortMonth(DateOnly date) => date.ToString("MMM", Turkish);

    public static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static string TimeRange(TimeOnly start, TimeSpan duration) => $"{Time(start)} – {Time(start.Add(duration))}";
}
