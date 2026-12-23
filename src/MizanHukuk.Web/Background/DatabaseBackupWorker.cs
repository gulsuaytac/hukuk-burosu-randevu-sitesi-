using MizanHukuk.Infrastructure.Persistence;

namespace MizanHukuk.Web.Background;

/// <summary>
/// Günlük veritabanı yedeği. Paylaşımlı hosting'de site ziyaretçi yokken uykuya geçebildiği için
/// "her gece 03:00" yerine her saat kontrol edilir: son yedek 24 saatten eskiyse yeni yedek alınır.
/// Eski yedekler <see cref="BackupOptions.KeepDays"/> gün sonra silinir.
/// </summary>
public sealed class DatabaseBackupWorker(SqliteDatabaseBackup backup, ILogger<DatabaseBackupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);
    private static readonly TimeSpan BackupInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!backup.IsAvailable) return;

        using var timer = new PeriodicTimer(CheckInterval);
        do
        {
            await BackupIfDueAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task BackupIfDueAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (backup.IsBackupDue(BackupInterval))
            {
                var file = await backup.CreateAsync(cancellationToken);
                logger.LogInformation("Veritabanı yedeği alındı: {File}", Path.GetFileName(file));
            }

            var deleted = backup.DeleteExpired();
            if (deleted > 0) logger.LogInformation("Süresi dolan {Count} yedek silindi.", deleted);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Yedek alınamazsa site çalışmaya devam eder; bir saat sonra yeniden denenir.
            logger.LogError(exception, "Veritabanı yedeği alınamadı. Klasör: {Folder}", backup.Folder);
        }
    }
}
