using MizanHukuk.Domain.Appointments;

namespace MizanHukuk.Application.Abstractions;

/// <summary>
/// Randevu olaylarını ilgililere bildirir (büro ve danışan).
/// Bildirim gönderilemese bile randevu işlemi geçerlidir; uygulamalar hatayı kendileri kaydeder, istisna fırlatmaz.
/// </summary>
public interface IAppointmentNotifier
{
    /// <summary>Yeni talep: büroya ayrıntılar, danışana "talebiniz alındı".</summary>
    /// <returns>Danışana e-posta gerçekten gönderildiyse <c>true</c>.</returns>
    Task<bool> NotifyRequestedAsync(Appointment appointment, CancellationToken cancellationToken);

    /// <summary>Randevu onaylandı veya iptal edildi: danışana bilgi verilir.</summary>
    /// <returns>Danışana e-posta gerçekten gönderildiyse <c>true</c>.</returns>
    Task<bool> NotifyStatusChangedAsync(Appointment appointment, CancellationToken cancellationToken);
}
