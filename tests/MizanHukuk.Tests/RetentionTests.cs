using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MizanHukuk.Application.Retention;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Infrastructure.Persistence;

namespace MizanHukuk.Tests;

/// <summary>KVKK aydınlatma metnindeki saklama süresinin gerçekten uygulandığını doğrular.</summary>
public sealed class RetentionTests
{
    private static Appointment AppointmentOn(DateOnly date) => Appointment.Request(
        new SlotKey(date, new TimeOnly(10, 0)), "İş Hukuku", MeetingType.Office,
        new ClientContact("Ayşe Yılmaz", "05320000000", "ayse@example.com"), null, DateTimeOffset.UtcNow);

    [Fact]
    public async Task Saklama_suresi_dolan_kayitlar_silinir_digerleri_kalir()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        var repository = new EfAppointmentRepository(db);

        var today = TestData.Today;                       // 19 Ekim 2026
        await repository.TryAddAsync(AppointmentOn(today.AddMonths(-13)), default); // 13 ay önce: silinmeli
        await repository.TryAddAsync(AppointmentOn(today.AddMonths(-12).AddDays(-1)), default); // 1 yıl + 1 gün: silinmeli
        await repository.TryAddAsync(AppointmentOn(today.AddMonths(-11)), default); // 11 ay önce: kalmalı
        await repository.TryAddAsync(AppointmentOn(TestData.Tuesday), default);     // gelecek: kalmalı

        var deleted = await new AppointmentRetentionService(repository, new FixedClock(today)).PurgeExpiredAsync(12, default);

        Assert.Equal(2, deleted);
        Assert.Equal(2, await db.Appointments.CountAsync());
        Assert.All(await db.Appointments.ToListAsync(), appointment => Assert.True(appointment.Date >= today.AddMonths(-12)));
    }

    [Fact]
    public async Task Gecersiz_saklama_suresi_reddedilir()
    {
        var service = new AppointmentRetentionService(new InMemoryAppointmentRepository(), new FixedClock(TestData.Today));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.PurgeExpiredAsync(0, default));
    }
}
