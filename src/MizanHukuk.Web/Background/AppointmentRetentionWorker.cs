using Microsoft.Extensions.Options;
using MizanHukuk.Application.Retention;
using MizanHukuk.Web.Configuration;

namespace MizanHukuk.Web.Background;

/// <summary>Site açıldığında ve sonra her gün bir kez, saklama süresi dolan randevuları siler.</summary>
public sealed class AppointmentRetentionWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<BookingOptions> bookingOptions,
    ILogger<AppointmentRetentionWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            await PurgeOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PurgeOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var retention = scope.ServiceProvider.GetRequiredService<AppointmentRetentionService>();
            var deleted = await retention.PurgeExpiredAsync(bookingOptions.Value.RetentionMonths, cancellationToken);
            if (deleted > 0) logger.LogInformation("Saklama süresi dolan {Count} randevu kaydı silindi.", deleted);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Silme bir gün başarısız olursa site çalışmaya devam eder; ertesi gün yeniden denenir.
            logger.LogError(exception, "Saklama süresi dolan randevular silinemedi.");
        }
    }
}
