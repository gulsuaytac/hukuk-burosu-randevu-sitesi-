using MizanHukuk.Application.Administration;
using MizanHukuk.Application.Booking;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Tests;

/// <summary>Avukat panelden durum değiştirdiğinde danışana e-postanın ne zaman gittiği.</summary>
public sealed class StatusNotificationTests
{
    private readonly InMemoryAppointmentRepository _repository = new();
    private readonly RecordingNotifier _notifier = new();
    private readonly FixedClock _clock = new(TestData.Today);

    private AppointmentAdminService Admin => new(_repository, _notifier, _clock);

    private async Task<Guid> BookAsync()
    {
        var booking = new BookingService(_repository, new SlotCalendar(TestData.Rules()), TestData.Catalog(), _notifier, _clock);
        return (await booking.BookAsync(TestData.ValidRequest(), default)).Value!.Appointment.Id;
    }

    [Theory]
    [InlineData(AppointmentStatus.Confirmed)]
    [InlineData(AppointmentStatus.Cancelled)]
    public async Task Onay_ve_iptalde_danisana_eposta_gider(AppointmentStatus status)
    {
        var id = await BookAsync();

        var outcome = await Admin.ChangeStatusAsync(id, status, default);

        Assert.Equal(ClientNotification.Sent, outcome.Notification);
        Assert.Equal([status], _notifier.StatusNotifications);
    }

    [Fact]
    public async Task Ayni_durum_tekrar_kaydedilirse_ikinci_eposta_gitmez()
    {
        var id = await BookAsync();
        await Admin.ChangeStatusAsync(id, AppointmentStatus.Confirmed, default);

        var second = await Admin.ChangeStatusAsync(id, AppointmentStatus.Confirmed, default);

        Assert.Equal(ClientNotification.NotNeeded, second.Notification);
        Assert.Single(_notifier.StatusNotifications);
    }

    [Fact]
    public async Task Onay_bekliyor_durumuna_alinmada_eposta_gitmez()
    {
        var id = await BookAsync();
        await Admin.ChangeStatusAsync(id, AppointmentStatus.Confirmed, default);

        var outcome = await Admin.ChangeStatusAsync(id, AppointmentStatus.Pending, default);

        Assert.Equal(ClientNotification.NotNeeded, outcome.Notification);
        Assert.Equal([AppointmentStatus.Confirmed], _notifier.StatusNotifications);
    }

    [Fact]
    public async Task Eposta_gonderilemezse_durum_yine_kaydedilir_ve_panel_uyarilir()
    {
        var id = await BookAsync();
        _notifier.StatusEmailSucceeds = false;

        var outcome = await Admin.ChangeStatusAsync(id, AppointmentStatus.Confirmed, default);

        Assert.Equal(StatusChangeResult.Updated, outcome.Result);
        Assert.Equal(ClientNotification.Failed, outcome.Notification);
        Assert.Equal(AppointmentStatus.Confirmed, _repository.Items.Single().Status);
    }
}
