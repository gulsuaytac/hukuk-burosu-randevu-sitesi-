using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MizanHukuk.Application.Administration;
using MizanHukuk.Application.Booking;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Infrastructure.Persistence;
using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Security;

namespace MizanHukuk.Tests;

/// <summary>Güvenlik incelemesinde bulunan açıkların tekrar ortaya çıkmamasını sağlayan testler.</summary>
public sealed class SecurityTests
{
    private readonly InMemoryAppointmentRepository _repository = new();
    private readonly FixedClock _clock = new(TestData.Today);

    private BookingService CreateBookingService() =>
        new(_repository, new SlotCalendar(TestData.Rules()), TestData.Catalog(), new RecordingNotifier(), _clock);

    [Fact]
    public async Task Tanimsiz_gorusme_sekli_reddedilir()
    {
        var result = await CreateBookingService().BookAsync(TestData.ValidRequest() with { MeetingType = (MeetingType)99 }, default);

        Assert.Equal(BookingError.MeetingTypeInvalid, result.Error);
        Assert.Empty(_repository.Items);
    }

    [Fact]
    public async Task Cok_uzun_alanlar_reddedilir()
    {
        var tooLongNote = new string('x', AppointmentLimits.Note + 1);

        var result = await CreateBookingService().BookAsync(TestData.ValidRequest() with { Note = tooLongNote }, default);

        Assert.Equal(BookingError.InputTooLong, result.Error);
    }

    [Fact]
    public async Task Panelde_tanimsiz_durum_kaydedilmez()
    {
        var booked = await CreateBookingService().BookAsync(TestData.ValidRequest(), default);

        var result = await new AppointmentAdminService(_repository, new RecordingNotifier(), _clock).ChangeStatusAsync(booked.Value!.Appointment.Id, (AppointmentStatus)7, default);

        Assert.Equal(StatusChangeResult.InvalidStatus, result.Result);
        Assert.Equal(AppointmentStatus.Pending, booked.Value.Appointment.Status);
    }

    [Fact]
    public async Task Saati_baskasina_verilmis_iptal_randevu_yeniden_acilamaz()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        var repository = new EfAppointmentRepository(db);
        var admin = new AppointmentAdminService(repository, new RecordingNotifier(), _clock);
        var slot = new SlotKey(TestData.Tuesday, new TimeOnly(9, 0));
        var contact = new ClientContact("Ayşe Yılmaz", "05320000000", "ayse@example.com");

        var first = Appointment.Request(slot, "İş Hukuku", MeetingType.Office, contact, null, DateTimeOffset.UtcNow);
        await repository.TryAddAsync(first, default);
        await admin.ChangeStatusAsync(first.Id, AppointmentStatus.Cancelled, default);
        await repository.TryAddAsync(Appointment.Request(slot, "Aile Hukuku", MeetingType.Phone, contact, null, DateTimeOffset.UtcNow), default);

        var result = await admin.ChangeStatusAsync(first.Id, AppointmentStatus.Confirmed, default);

        Assert.Equal(StatusChangeResult.SlotTaken, result.Result);
    }

    private static AdminAuthenticator Authenticator(string passwordHash) =>
        new(Options.Create(new AdminOptions { Username = "admin", PasswordHash = passwordHash }), TimeProvider.System);

    [Fact]
    public void Dogru_sifreyle_giris_yapilir_yanlisla_yapilamaz()
    {
        var authenticator = Authenticator(AdminAuthenticator.HashPassword("dogru-sifre-123"));

        Assert.True(authenticator.VerifyCredentials("admin", "dogru-sifre-123"));
        Assert.False(authenticator.VerifyCredentials("admin", "yanlis-sifre-123"));
        Assert.False(authenticator.VerifyCredentials("baskasi", "dogru-sifre-123"));
    }

    [Fact]
    public void Sifre_ayarlanmamissa_hic_kimse_giris_yapamaz()
    {
        var authenticator = Authenticator(passwordHash: "");

        Assert.False(authenticator.IsConfigured);
        Assert.False(authenticator.VerifyCredentials("admin", ""));
        Assert.False(authenticator.VerifyCredentials("admin", "herhangi-bir-sey"));
    }

    [Theory]
    [InlineData("duz-metin-sifre")]          // şifrenin kendisi yazılmış
    [InlineData("AQAAAA")]              // kesilmiş özet
    [InlineData("bm90LWEtaGFzaA==")]    // Base64 ama özet değil
    public void Ozet_yerine_baska_bir_sey_yazilirsa_giris_guvenle_kapali_kalir(string wrongValue)
    {
        var authenticator = Authenticator(passwordHash: wrongValue);

        Assert.False(authenticator.IsConfigured);
        Assert.NotNull(authenticator.ConfigurationProblem);
        Assert.False(authenticator.VerifyCredentials("admin", wrongValue)); // hata fırlatmaz, girişi reddeder
    }

    [Fact]
    public void Sifre_ozeti_sifrenin_kendisini_icermez()
    {
        var hash = AdminAuthenticator.HashPassword("gizli-sifre-123");

        Assert.DoesNotContain("gizli-sifre-123", hash);
        Assert.NotEqual(hash, AdminAuthenticator.HashPassword("gizli-sifre-123")); // her seferinde farklı tuz (salt)
    }
}
