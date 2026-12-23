using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Infrastructure.Persistence;

namespace MizanHukuk.Tests;

public sealed class DatabaseInitializerTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public DatabaseInitializerTests() => _connection.Open();

    public void Dispose() => _connection.Dispose();

    private AppDbContext CreateContext() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private static Appointment NewAppointment() => Appointment.Request(
        new SlotKey(TestData.Tuesday, new TimeOnly(9, 0)), "İş Hukuku", MeetingType.Office,
        new ClientContact("Ayşe Yılmaz", "05320000000", "ayse@example.com"), null, DateTimeOffset.UtcNow);

    [Fact]
    public async Task Bos_veritabani_migrationlarla_olusturulur()
    {
        await using var db = CreateContext();

        await DatabaseInitializer.MigrateAsync(db);

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.True(await new EfAppointmentRepository(db).TryAddAsync(NewAppointment(), default));
    }

    [Fact]
    public async Task Eski_yontemle_olusturulmus_veritabanindaki_kayitlar_korunur()
    {
        await using (var legacy = CreateContext())
        {
            await legacy.Database.EnsureCreatedAsync(); // ilk sürümlerin yaptığı gibi
            await new EfAppointmentRepository(legacy).TryAddAsync(NewAppointment(), default);
        }

        await using var db = CreateContext();
        await DatabaseInitializer.MigrateAsync(db);
        await DatabaseInitializer.MigrateAsync(db); // ikinci açılış da sorunsuz olmalı

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(1, await db.Appointments.CountAsync());
    }
}
