using MizanHukuk.Application.Administration;
using MizanHukuk.Application.Availability;
using MizanHukuk.Application.Booking;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Tests;

public sealed class BookingServiceTests
{
    private readonly InMemoryAppointmentRepository _repository = new();
    private readonly FixedClock _clock = new(TestData.Today);
    private readonly SlotCalendar _calendar = new(TestData.Rules());
    private readonly RecordingNotifier _notifier = new();

    private BookingService CreateService() => new(_repository, _calendar, TestData.Catalog(), _notifier, _clock);

    [Fact]
    public async Task Basarili_randevuda_bildirim_gonderilir_basarisizda_gonderilmez()
    {
        var service = CreateService();
        await service.BookAsync(TestData.ValidRequest(), default);
        await service.BookAsync(TestData.ValidRequest(), default);               // aynı saat: reddedilir
        await service.BookAsync(TestData.ValidRequest() with { Consent = false }, default); // eksik bilgi

        Assert.Single(_notifier.Notified);
    }

    [Fact]
    public async Task Gecerli_talep_onay_bekleyen_randevu_olusturur()
    {
        var result = await CreateService().BookAsync(TestData.ValidRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Pending, result.Value!.Appointment.Status);
        Assert.Equal("MZN-1020-0930", result.Value.Appointment.ReferenceCode("MZN"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)] // SMTP ayarlı değil veya gönderim hatası
    public async Task Randevu_sonucu_danisana_epostanin_gidip_gitmedigini_bildirir(bool emailSent)
    {
        _notifier.RequestEmailSucceeds = emailSent;

        var result = await CreateService().BookAsync(TestData.ValidRequest(), default);

        Assert.True(result.IsSuccess); // e-posta gitmese de randevu kaydedilir
        Assert.Equal(emailSent, result.Value!.ConfirmationEmailSent);
    }

    [Fact]
    public async Task Ayni_saat_iki_kez_alinamaz()
    {
        var service = CreateService();
        await service.BookAsync(TestData.ValidRequest(), CancellationToken.None);

        var second = await service.BookAsync(TestData.ValidRequest(), CancellationToken.None);

        Assert.Equal(BookingError.SlotTaken, second.Error);
    }

    [Fact]
    public async Task Iptal_edilen_randevunun_saati_yeniden_alinabilir()
    {
        var service = CreateService();
        var first = await service.BookAsync(TestData.ValidRequest(), CancellationToken.None);
        await new AppointmentAdminService(_repository, new RecordingNotifier(), _clock).ChangeStatusAsync(first.Value!.Appointment.Id, AppointmentStatus.Cancelled, CancellationToken.None);

        var again = await service.BookAsync(TestData.ValidRequest(), CancellationToken.None);

        Assert.True(again.IsSuccess);
    }

    [Theory]
    [InlineData(2026, 10, 29)] // tatil
    [InlineData(2026, 10, 19)] // bugün
    [InlineData(2026, 10, 24)] // cumartesi
    public async Task Sunulmayan_gune_randevu_verilmez(int year, int month, int day)
    {
        var result = await CreateService().BookAsync(TestData.ValidRequest(new DateOnly(year, month, day)), CancellationToken.None);

        Assert.Equal(BookingError.SlotUnavailable, result.Error);
    }

    [Fact]
    public async Task Calisma_saatleri_disina_randevu_verilmez()
    {
        var result = await CreateService().BookAsync(TestData.ValidRequest(time: new TimeOnly(20, 0)), CancellationToken.None);

        Assert.Equal(BookingError.SlotUnavailable, result.Error);
    }

    [Fact]
    public async Task Eksik_bilgi_ilk_hatayla_reddedilir()
    {
        var service = CreateService();
        var valid = TestData.ValidRequest();

        Assert.Equal(BookingError.PracticeAreaRequired, (await service.BookAsync(valid with { PracticeArea = "Uydurma" }, default)).Error);
        Assert.Equal(BookingError.SlotRequired, (await service.BookAsync(valid with { Time = null }, default)).Error);
        Assert.Equal(BookingError.NameRequired, (await service.BookAsync(valid with { FullName = " A " }, default)).Error);
        Assert.Equal(BookingError.PhoneInvalid, (await service.BookAsync(valid with { Phone = "123" }, default)).Error);
        Assert.Equal(BookingError.EmailInvalid, (await service.BookAsync(valid with { Email = "ayse@" }, default)).Error);
        Assert.Equal(BookingError.ConsentRequired, (await service.BookAsync(valid with { Consent = false }, default)).Error);
    }

    [Fact]
    public async Task Diger_konusu_her_zaman_secilebilir()
    {
        var result = await CreateService().BookAsync(TestData.ValidRequest() with { PracticeArea = PracticeAreaCatalog.Other }, default);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Musaitlik_dolu_ve_bos_saatleri_gosterir()
    {
        await CreateService().BookAsync(TestData.ValidRequest(time: new TimeOnly(9, 0)), default);

        var days = await new AvailabilityService(_repository, _calendar, _clock).GetUpcomingAsync(default);

        Assert.Equal(TestData.Tuesday, days[0].Date);
        Assert.False(days[0].Slots[0].IsFree);
        Assert.Equal(new SlotAvailability(new TimeOnly(9, 30), IsFree: true), days[0].Slots[1]);
        Assert.True(days[0].IsBookable);
    }
}
