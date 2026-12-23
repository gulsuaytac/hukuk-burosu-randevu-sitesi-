using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Infrastructure.Persistence;

namespace MizanHukuk.Tests;

/// <summary>Günlük veritabanı yedeği: tutarlı kopya, 24 saat kuralı, eski yedeklerin silinmesi.</summary>
public sealed class DatabaseBackupTests : IDisposable
{
    private sealed class MovableTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "mizan-backup-test-" + Guid.NewGuid().ToString("N"));
    private readonly MovableTime _time = new(new DateTimeOffset(2026, 12, 14, 1, 0, 0, TimeSpan.Zero));
    private string DatabasePath => Path.Combine(_folder, "mizanhukuk.db");
    private string ConnectionString => $"Data Source={DatabasePath}";

    public DatabaseBackupTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    private SqliteDatabaseBackup Backup(int keepDays = 14) => new(ConnectionString, new BackupOptions { KeepDays = keepDays }, _time);

    private AppDbContext Context(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);

    private async Task SeedAsync()
    {
        await using var db = Context(ConnectionString);
        await DatabaseInitializer.MigrateAsync(db);
        await new EfAppointmentRepository(db).TryAddAsync(Appointment.Request(
            new SlotKey(TestData.Tuesday, new TimeOnly(9, 0)), "İş Hukuku", MeetingType.Office,
            new ClientContact("Ayşe Yılmaz", "05320000000", "ayse@example.com"), null, DateTimeOffset.UtcNow), default);
    }

    [Fact]
    public async Task Yedek_kayitlarin_tam_kopyasini_icerir_ve_veritabaninin_yanina_alinir()
    {
        await SeedAsync();

        var file = await Backup().CreateAsync(default);

        Assert.Equal(Path.Combine(_folder, "backups", "mizanhukuk-20261214-010000.db"), file);
        await using var copy = Context($"Data Source={file}");
        Assert.Equal(1, await copy.Set<Appointment>().CountAsync());
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(file)!, "*.tmp"));
    }

    [Fact]
    public async Task Yeni_yedek_ancak_24_saat_gecince_alinir()
    {
        await SeedAsync();
        var backup = Backup();
        Assert.True(backup.IsBackupDue(TimeSpan.FromHours(24))); // hiç yedek yok

        await backup.CreateAsync(default);
        _time.Now += TimeSpan.FromHours(23);
        Assert.False(backup.IsBackupDue(TimeSpan.FromHours(24)));

        _time.Now += TimeSpan.FromHours(1);
        Assert.True(backup.IsBackupDue(TimeSpan.FromHours(24)));
    }

    [Fact]
    public async Task Saklama_suresini_asan_yedekler_silinir_digerleri_kalir()
    {
        await SeedAsync();
        var backup = Backup(keepDays: 14);
        await backup.CreateAsync(default);           // 14 Aralık
        _time.Now += TimeSpan.FromDays(10);
        await backup.CreateAsync(default);           // 24 Aralık

        _time.Now += TimeSpan.FromDays(5);           // 29 Aralık: ilki 15 günlük
        Assert.Equal(1, backup.DeleteExpired());
        Assert.Single(Directory.GetFiles(backup.Folder, "*.db"));
    }

    [Fact]
    public void Bellek_ici_veritabani_yedeklenmez()
    {
        var backup = new SqliteDatabaseBackup("Data Source=:memory:", new BackupOptions(), _time);

        Assert.False(backup.IsAvailable);
        Assert.False(backup.IsBackupDue(TimeSpan.FromHours(24)));
    }
}

public sealed class SqlitePathsTests
{
    [Fact]
    public void Goreli_veritabani_yolu_site_klasorune_gore_cozulur_ve_klasor_olusturulur()
    {
        var root = Path.Combine(Path.GetTempPath(), "mizan-paths-" + Guid.NewGuid().ToString("N"));
        try
        {
            var resolved = SqlitePaths.ResolveConnectionString("Data Source=App_Data/mizanhukuk.db", root);

            Assert.Equal($"Data Source={Path.Combine(root, "App_Data", "mizanhukuk.db")}", resolved);
            Assert.True(Directory.Exists(Path.Combine(root, "App_Data")));
            Assert.Equal("Data Source=:memory:", SqlitePaths.ResolveConnectionString("Data Source=:memory:", root));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }
}
