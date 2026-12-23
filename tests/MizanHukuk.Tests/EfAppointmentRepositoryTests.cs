using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Infrastructure.Persistence;

namespace MizanHukuk.Tests;

/// <summary>Gerçek SQLite (bellekte) ile veritabanı katmanını test eder.</summary>
public sealed class EfAppointmentRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public EfAppointmentRepositoryTests() => _connection.Open();

    public void Dispose() => _connection.Dispose();

    private AppDbContext CreateContext()
    {
        var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        context.Database.EnsureCreated();
        return context;
    }

    private static Appointment NewAppointment(TimeOnly time) => Appointment.Request(
        new SlotKey(TestData.Tuesday, time), "İş Hukuku", MeetingType.Phone,
        new ClientContact("Ayşe Yılmaz", "05320000000", "ayse@example.com"), "not", DateTimeOffset.UtcNow);

    [Fact]
    public async Task Randevu_kaydedilir_ve_geri_okunur()
    {
        await using (var context = CreateContext())
        {
            Assert.True(await new EfAppointmentRepository(context).TryAddAsync(NewAppointment(new TimeOnly(9, 0)), default));
        }

        await using var readContext = CreateContext();
        var saved = Assert.Single(await new EfAppointmentRepository(readContext).ListFromAsync(TestData.Today, default));
        Assert.Equal("Ayşe Yılmaz", saved.Client.FullName);
        Assert.Equal(MeetingType.Phone, saved.MeetingType);
    }

    [Fact]
    public async Task Veritabani_ayni_saate_ikinci_aktif_randevuyu_reddeder()
    {
        await using var context = CreateContext();
        var repository = new EfAppointmentRepository(context);
        await repository.TryAddAsync(NewAppointment(new TimeOnly(9, 0)), default);

        // Ön kontrolü atlayıp doğrudan yazarak benzersiz indeksin çalıştığını doğrular.
        context.Appointments.Add(NewAppointment(new TimeOnly(9, 0)));
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Iptal_edilen_saat_bos_sayilir()
    {
        await using var context = CreateContext();
        var repository = new EfAppointmentRepository(context);
        var appointment = NewAppointment(new TimeOnly(9, 0));
        await repository.TryAddAsync(appointment, default);

        appointment.ChangeStatus(AppointmentStatus.Cancelled);
        Assert.True(await repository.TrySaveChangesAsync(default));

        Assert.Empty(await repository.GetTakenSlotsAsync(TestData.Today, TestData.Tuesday, default));
        Assert.True(await repository.TryAddAsync(NewAppointment(new TimeOnly(9, 0)), default));
    }
}
