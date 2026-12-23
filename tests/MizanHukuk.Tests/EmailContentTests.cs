using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MizanHukuk.Application.Abstractions;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Notifications;

namespace MizanHukuk.Tests;

/// <summary>Danışana giden onay ve iptal e-postalarının içeriği.</summary>
public sealed class EmailContentTests
{
    private sealed class CapturingEmailSender : IEmailSender
    {
        public List<EmailMessage> Sent { get; } = [];
        public bool IsConfigured => true;

        public Task<EmailDelivery> SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            Sent.Add(message);
            return Task.FromResult(EmailDelivery.Sent);
        }
    }

    private readonly CapturingEmailSender _sender = new();

    private AppointmentEmailNotifier Notifier(string address = "") => new(
        _sender,
        Options.Create(new FirmOptions
        {
            Name = "Mizan Hukuk", LawyerName = "Av. Ad Soyad", Email = "bilgi@example.com",
            PhoneDisplay = "0 555 000 00 00", Address = address, ReferencePrefix = "MZN",
        }),
        new SlotCalendar(TestData.Rules()),
        NullLogger<AppointmentEmailNotifier>.Instance);

    private static Appointment Appointment(MeetingType type, AppointmentStatus status)
    {
        var appointment = MizanHukuk.Domain.Appointments.Appointment.Request(
            new SlotKey(TestData.Tuesday, new TimeOnly(9, 30)), "Miras Hukuku", type,
            new ClientContact("Ayşe Yılmaz", "0532 111 22 33", "ayse@example.com"), null, DateTimeOffset.UtcNow);
        appointment.ChangeStatus(status);
        return appointment;
    }

    [Fact]
    public async Task Onay_epostasi_danisana_gider_ve_tarih_bilgisini_icerir()
    {
        var sent = await Notifier().NotifyStatusChangedAsync(Appointment(MeetingType.Office, AppointmentStatus.Confirmed), default);

        var email = Assert.Single(_sender.Sent);
        Assert.True(sent);
        Assert.Equal("ayse@example.com", email.ToAddress);
        Assert.StartsWith("Randevunuz onaylandı", email.Subject);
        Assert.Contains("20 Ekim Salı, 09:30 – 10:00", email.PlainTextBody);
        Assert.Contains("onaylanmıştır", email.PlainTextBody);
        Assert.Contains("MZN-1020-0930", email.PlainTextBody);
    }

    [Fact]
    public async Task Talep_epostasi_randevu_bilgilerini_ve_hazir_olun_uyarisini_icerir()
    {
        var sent = await Notifier().NotifyRequestedAsync(Appointment(MeetingType.Video, AppointmentStatus.Pending), default);

        var email = Assert.Single(_sender.Sent, message => message.ToAddress == "ayse@example.com");
        Assert.True(sent);
        Assert.StartsWith("Randevu talebiniz alındı", email.Subject);
        Assert.Contains("20 Ekim Salı, 09:30 – 10:00", email.PlainTextBody);
        Assert.Contains("Miras Hukuku", email.PlainTextBody);
        Assert.Contains("MZN-1020-0930", email.PlainTextBody);
        Assert.Contains("randevu saatinizde hazır olunuz", email.PlainTextBody);
    }

    [Theory]
    [InlineData(MeetingType.Office, "", "Görüşme adresi size ayrıca bildirilecektir.")]
    [InlineData(MeetingType.Office, "Atatürk Cad. No: 1", "Görüşme adresi: Atatürk Cad. No: 1")]
    [InlineData(MeetingType.Video, "", "Görüşme bağlantısı")]
    [InlineData(MeetingType.Phone, "", "0532 111 22 33 numaranızdan aranacaksınız")]
    public async Task Onay_epostasi_gorusme_sekline_gore_bilgi_verir(MeetingType type, string address, string expected)
    {
        await Notifier(address).NotifyStatusChangedAsync(Appointment(type, AppointmentStatus.Confirmed), default);

        Assert.Contains(expected, Assert.Single(_sender.Sent).PlainTextBody);
    }

    [Fact]
    public async Task Iptal_epostasi_yeni_randevu_icin_iletisim_bilgisi_verir()
    {
        await Notifier().NotifyStatusChangedAsync(Appointment(MeetingType.Phone, AppointmentStatus.Cancelled), default);

        var email = Assert.Single(_sender.Sent);
        Assert.StartsWith("Randevunuz iptal edildi", email.Subject);
        Assert.Contains("iptal edilmiştir", email.PlainTextBody);
        Assert.Contains("0 555 000 00 00", email.PlainTextBody);
    }
}
