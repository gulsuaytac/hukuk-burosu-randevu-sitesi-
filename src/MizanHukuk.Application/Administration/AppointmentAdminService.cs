using MizanHukuk.Application.Abstractions;
using MizanHukuk.Domain.Appointments;

namespace MizanHukuk.Application.Administration;

public enum StatusChangeResult
{
    Updated,
    NotFound,
    InvalidStatus,

    /// <summary>İptal edilmiş randevu yeniden açılmak istendi ama o saat bu arada başkasına verildi.</summary>
    SlotTaken,
}

public enum ClientNotification
{
    /// <summary>Bu değişiklik için danışana e-posta gerekmiyor (ör. durum aynı kaldı veya "Onay bekliyor"a alındı).</summary>
    NotNeeded,
    Sent,

    /// <summary>E-posta gönderilmeliydi ama gönderilemedi (SMTP ayarlı değil veya hata oluştu).</summary>
    Failed,
}

public sealed record StatusChangeOutcome(StatusChangeResult Result, ClientNotification Notification = ClientNotification.NotNeeded);

/// <summary>Büro panelindeki işlemler: talepleri listeleme ve durum değiştirme.</summary>
public sealed class AppointmentAdminService(IAppointmentRepository repository, IAppointmentNotifier notifier, IClock clock)
{
    private const int HistoryDays = 30;

    /// <summary>Son 30 günden itibaren tüm talepler.</summary>
    public Task<IReadOnlyList<Appointment>> ListRecentAsync(CancellationToken cancellationToken) =>
        repository.ListFromAsync(clock.Today.AddDays(-HistoryDays), cancellationToken);

    public async Task<StatusChangeOutcome> ChangeStatusAsync(Guid appointmentId, AppointmentStatus status, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(status)) return new(StatusChangeResult.InvalidStatus);

        var appointment = await repository.FindAsync(appointmentId, cancellationToken);
        if (appointment is null) return new(StatusChangeResult.NotFound);

        var previousStatus = appointment.Status;
        appointment.ChangeStatus(status);
        if (!await repository.TrySaveChangesAsync(cancellationToken)) return new(StatusChangeResult.SlotTaken);

        if (!ShouldNotifyClient(previousStatus, status)) return new(StatusChangeResult.Updated);

        var sent = await notifier.NotifyStatusChangedAsync(appointment, cancellationToken);
        return new(StatusChangeResult.Updated, sent ? ClientNotification.Sent : ClientNotification.Failed);
    }

    /// <summary>Danışan yalnızca onay ve iptalde, durum gerçekten değiştiyse bilgilendirilir (aynı e-posta iki kez gitmez).</summary>
    private static bool ShouldNotifyClient(AppointmentStatus previous, AppointmentStatus current) =>
        previous != current && current is AppointmentStatus.Confirmed or AppointmentStatus.Cancelled;
}
