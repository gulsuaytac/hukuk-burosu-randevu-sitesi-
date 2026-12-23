using MizanHukuk.Application.Abstractions;

namespace MizanHukuk.Application.Retention;

/// <summary>
/// KVKK m.7 ve aydınlatma metnindeki saklama süresi: randevu tarihinin üzerinden belirlenen süre geçen
/// kayıtlar kalıcı olarak silinir. Gereğinden uzun veri saklanmaz.
/// </summary>
public sealed class AppointmentRetentionService(IAppointmentRepository repository, IClock clock)
{
    /// <returns>Silinen randevu sayısı.</returns>
    public Task<int> PurgeExpiredAsync(int retentionMonths, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(retentionMonths, 1);
        return repository.DeleteDatedBeforeAsync(CutoffDate(retentionMonths), cancellationToken);
    }

    /// <summary>Bu tarihten önceki randevular silinir.</summary>
    public DateOnly CutoffDate(int retentionMonths) => clock.Today.AddMonths(-retentionMonths);
}
