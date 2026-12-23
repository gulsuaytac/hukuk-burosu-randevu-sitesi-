using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace MizanHukuk.Infrastructure.Persistence;

/// <summary>
/// Site açılırken veritabanını en güncel şemaya getirir (EF Core migration'ları).
/// İlk sürümler veritabanını migration kullanmadan (EnsureCreated) oluşturuyordu; böyle bir veritabanı
/// bulunursa içindeki kayıtlara dokunmadan migration geçmişine "ilk sürüm uygulanmış" olarak işlenir.
/// </summary>
internal static class DatabaseInitializer
{
    private const string HistoryTable = "__EFMigrationsHistory";

    public static async Task MigrateAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await AdoptDatabaseCreatedWithoutMigrationsAsync(db, cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
    }

    private static async Task AdoptDatabaseCreatedWithoutMigrationsAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Database.CanConnectAsync(cancellationToken)) return;
        if (await TableExistsAsync(db, HistoryTable, cancellationToken)) return;
        if (!await TableExistsAsync(db, "Appointments", cancellationToken)) return;

        var initialMigration = db.Database.GetMigrations().First();
        await db.Database.ExecuteSqlRawAsync(
            $"CREATE TABLE \"{HistoryTable}\" (\"MigrationId\" TEXT NOT NULL CONSTRAINT \"PK_{HistoryTable}\" PRIMARY KEY, \"ProductVersion\" TEXT NOT NULL);",
            cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ({initialMigration}, {EfProductVersion()});",
            cancellationToken);
    }

    private static async Task<bool> TableExistsAsync(AppDbContext db, string table, CancellationToken cancellationToken) =>
        await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS \"Value\" FROM sqlite_master WHERE type = 'table' AND name = {table}")
            .SingleAsync(cancellationToken) > 0;

    private static string EfProductVersion() =>
        typeof(DbContext).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];
}
