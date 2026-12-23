using Microsoft.Extensions.Options;
using MizanHukuk.Application.Abstractions;
using MizanHukuk.Application.Common;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Presentation;

namespace MizanHukuk.Web.Notifications;

/// <summary>
/// Randevu e-postaları:
///   yeni talep  → büroya ayrıntılar + danışana "talebiniz alındı"
///   onaylandı   → danışana görüşme bilgileri
///   iptal edildi → danışana iptal bildirimi
/// Gönderim hatası randevu işlemini bozmaz; yalnızca loglanır.
/// </summary>
public sealed class AppointmentEmailNotifier(
    IEmailSender emailSender,
    IOptions<FirmOptions> firmOptions,
    SlotCalendar calendar,
    ILogger<AppointmentEmailNotifier> logger) : IAppointmentNotifier
{
    private FirmOptions Firm => firmOptions.Value;

    public async Task<bool> NotifyRequestedAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        await TrySendAsync(OfficeRequestMessage(appointment), cancellationToken);
        return await TrySendAsync(ClientRequestMessage(appointment), cancellationToken);
    }

    public Task<bool> NotifyStatusChangedAsync(Appointment appointment, CancellationToken cancellationToken) =>
        appointment.Status switch
        {
            AppointmentStatus.Confirmed => TrySendAsync(ClientConfirmedMessage(appointment), cancellationToken),
            AppointmentStatus.Cancelled => TrySendAsync(ClientCancelledMessage(appointment), cancellationToken),
            _ => Task.FromResult(false),
        };

    /// <returns>E-posta gerçekten gönderildiyse <c>true</c>.</returns>
    private async Task<bool> TrySendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return await emailSender.SendAsync(message, cancellationToken) == EmailDelivery.Sent;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "E-posta gönderilemedi. Alıcı: {To}", PersonalDataMask.Email(message.ToAddress));
            return false;
        }
    }

    private string When(Appointment appointment) =>
        $"{Labels.LongDate(appointment.Date)}, {Labels.TimeRange(appointment.Time, calendar.SlotDuration)}";

    private string Reference(Appointment appointment) => appointment.ReferenceCode(Firm.ReferencePrefix);

    /// <summary>Danışan e-postalarında ortak randevu bilgisi bloğu.</summary>
    private string AppointmentSummary(Appointment appointment) => $"""
        Tarih / saat   : {When(appointment)}
        Konu           : {appointment.PracticeArea}
        Görüşme şekli  : {Labels.MeetingTypeName(appointment.MeetingType)}
        Referans kodu  : {Reference(appointment)}
        """;

    private string Signature => $"""
        {Firm.LawyerName}
        {Firm.Name}
        Telefon: {Firm.PhoneDisplay}
        {Firm.Email}
        """;

    private string ChangeOrCancelHint =>
        $"Randevunuzu değiştirmek veya iptal etmek için {Firm.PhoneDisplay} numarasını arayabilirsiniz.";

    /// <summary>Onay e-postasında, görüşme şekline göre danışanın bilmesi gereken bilgi.</summary>
    private string MeetingDetails(Appointment appointment) => appointment.MeetingType switch
    {
        MeetingType.Office => Firm.HasAddress
            ? $"Görüşme adresi: {Firm.Address}"
            : "Görüşme adresi size ayrıca bildirilecektir.",
        MeetingType.Video => "Görüşme bağlantısı, randevu saatinden önce bu e-posta adresine ayrıca gönderilecektir.",
        MeetingType.Phone => $"Randevu saatinde {appointment.Client.Phone} numaranızdan aranacaksınız.",
        _ => string.Empty,
    };

    private EmailMessage OfficeRequestMessage(Appointment appointment) => new(
        ToAddress: Firm.NotificationEmail,
        ToName: Firm.Name,
        Subject: $"Yeni randevu talebi: {Labels.LongDate(appointment.Date)} {Labels.Time(appointment.Time)} – {appointment.PracticeArea}",
        PlainTextBody: $"""
            Yeni bir randevu talebi alındı.

            Referans : {Reference(appointment)}
            Tarih    : {When(appointment)}
            Konu     : {appointment.PracticeArea}
            Şekil    : {Labels.MeetingTypeName(appointment.MeetingType)}

            Ad soyad : {appointment.Client.FullName}
            Telefon  : {appointment.Client.Phone}
            E-posta  : {appointment.Client.Email}

            Not:
            {appointment.Note ?? "—"}

            Talebi onayladığınızda veya iptal ettiğinizde danışana otomatik olarak e-posta gider.
            Büro paneli: /Admin
            """,
        ReplyToAddress: appointment.Client.Email);

    private EmailMessage ClientRequestMessage(Appointment appointment) => new(
        ToAddress: appointment.Client.Email,
        ToName: appointment.Client.FullName,
        Subject: $"Randevu talebiniz alındı ({Reference(appointment)})",
        PlainTextBody: $"""
            Sayın {appointment.Client.FullName},

            Randevu talebiniz alınmıştır. Randevu bilgileriniz aşağıdadır:

            {AppointmentSummary(appointment)}

            Randevunuz onaylandığında size ayrıca bilgi verilecektir.
            Lütfen randevu saatinizde hazır olunuz.

            {ChangeOrCancelHint}

            {Signature}
            """,
        ReplyToAddress: Firm.Email);

    private EmailMessage ClientConfirmedMessage(Appointment appointment) => new(
        ToAddress: appointment.Client.Email,
        ToName: appointment.Client.FullName,
        Subject: $"Randevunuz onaylandı – {Labels.LongDate(appointment.Date)} {Labels.Time(appointment.Time)}",
        PlainTextBody: $"""
            Sayın {appointment.Client.FullName},

            Randevunuz onaylanmıştır. Randevu bilgileriniz aşağıdadır:

            {AppointmentSummary(appointment)}

            {MeetingDetails(appointment)}
            Lütfen randevu saatinizde hazır olunuz.

            Görüşmeden önce konuyla ilgili sözleşme, tebligat, yazışma gibi belgeleri hazır bulundurmanızı rica ederiz.
            Tebligat aldıysanız tebliğ tarihini not ediniz; itiraz süreleri bu tarihten başlar.

            {ChangeOrCancelHint}

            {Signature}
            """,
        ReplyToAddress: Firm.Email);

    private EmailMessage ClientCancelledMessage(Appointment appointment)
    {
        var newBookingHint = string.IsNullOrWhiteSpace(Firm.WebsiteUrl)
            ? $"Yeni bir randevu için {Firm.PhoneDisplay} numarasından bize ulaşabilirsiniz."
            : $"Yeni bir randevu için {Firm.WebsiteUrl.TrimEnd('/')}/#randevu adresinden uygun bir saat seçebilir ya da {Firm.PhoneDisplay} numarasından bize ulaşabilirsiniz.";

        return new(
            ToAddress: appointment.Client.Email,
            ToName: appointment.Client.FullName,
            Subject: $"Randevunuz iptal edildi – {Labels.LongDate(appointment.Date)} {Labels.Time(appointment.Time)}",
            PlainTextBody: $"""
                Sayın {appointment.Client.FullName},

                {When(appointment)} tarihindeki {appointment.PracticeArea} konulu randevunuz iptal edilmiştir.

                {newBookingHint}

                Referans kodunuz: {Reference(appointment)}

                {Signature}
                """,
            ReplyToAddress: Firm.Email);
    }
}
