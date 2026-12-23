using System.Globalization;
using Microsoft.Data.Sqlite;

namespace MizanHukuk.Infrastructure.Persistence;

/// <summary>appsettings.json → "Backup"</summary>
public sealed class BackupOptions
{
    public const string Section = "Backup";

    public bool Enabled { get; set; } = true;

    /// <summary>Yedek klasörü. Boşsa veritabanı dosyasının yanındaki "backups" klasörü kullanılır (web kökünün dışında olmalı).</summary>
    public string Folder { get; set; } = string.Empty;

    /// <summary>Bu kadar günden eski yedekler silinir (KVKK: silinen kayıtlar yedeklerde de uzun süre kalmasın).</summary>
    public int KeepDays { get; set; } = 14;
}

/// <summary>
/// SQLite veritabanının tutarlı bir kopyasını alır ("VACUUM INTO": site çalışırken de güvenlidir)
/// ve eski yedekleri siler. Dosya adı yedeğin alındığı zamanı içerir: mizanhukuk-20261214-031500.db (UTC).
/// </summary>
public sealed class SqliteDatabaseBackup
{
    private const string FilePrefix = "mizanhukuk-";
    private const string TimeFormat = "yyyyMMdd-HHmmss";

    private readonly string _connectionString;
    private readonly BackupOptions _options;
    private readonly TimeProvider _time;

    public SqliteDatabaseBackup(string connectionString, BackupOptions options, TimeProvider time)
    {
        _connectionString = connectionString;
        _options = options;
        _time = time;

        var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
        IsAvailable = options.Enabled && !string.IsNullOrWhiteSpace(dataSource) && dataSource != ":memory:";
        Folder = !string.IsNullOrWhiteSpace(options.Folder)
            ? Path.GetFullPath(options.Folder)
            : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(IsAvailable ? dataSource : "."))!, "backups");
    }

    /// <summary>Yedekleme açık ve veritabanı bir dosya mı?</summary>
    public bool IsAvailable { get; }

    public string Folder { get; }

    /// <summary>En son alınan yedeğin zamanı; hiç yedek yoksa null.</summary>
    public DateTimeOffset? LatestBackupTime() =>
        Backups().Select(backup => (DateTimeOffset?)backup.TakenAt).Max();

    public bool IsBackupDue(TimeSpan interval) =>
        IsAvailable && (LatestBackupTime() is not { } latest || _time.GetUtcNow() - latest >= interval);

    /// <returns>Oluşturulan yedek dosyasının yolu.</returns>
    public async Task<string> CreateAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Folder);
        var target = Path.Combine(Folder, $"{FilePrefix}{_time.GetUtcNow().UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture)}.db");
        var temporary = target + ".tmp";
        File.Delete(temporary);

        await using (var connection = new SqliteConnection(_connectionString))
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = $"VACUUM INTO '{temporary.Replace("'", "''")}'";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        SqliteConnection.ClearAllPools(); // Windows'ta dosya kilidi kalmasın

        // Yarım kalan bir kopya hiçbir zaman "yedek" sayılmasın: önce geçici adla yazılır, bitince adlandırılır.
        File.Move(temporary, target, overwrite: true);
        return target;
    }

    /// <returns>Silinen yedek sayısı.</returns>
    public int DeleteExpired()
    {
        var cutoff = _time.GetUtcNow() - TimeSpan.FromDays(_options.KeepDays);
        var expired = Backups().Where(backup => backup.TakenAt < cutoff).ToList();
        foreach (var backup in expired) File.Delete(backup.Path);
        return expired.Count;
    }

    private IEnumerable<(string Path, DateTimeOffset TakenAt)> Backups()
    {
        if (!Directory.Exists(Folder)) yield break;

        foreach (var path in Directory.EnumerateFiles(Folder, $"{FilePrefix}*.db"))
        {
            var stamp = System.IO.Path.GetFileNameWithoutExtension(path)[FilePrefix.Length..];
            if (DateTime.TryParseExact(stamp, TimeFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var takenAt))
                yield return (path, new DateTimeOffset(takenAt, TimeSpan.Zero));
        }
    }
}
