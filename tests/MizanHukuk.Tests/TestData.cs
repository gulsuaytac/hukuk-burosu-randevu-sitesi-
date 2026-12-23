using MizanHukuk.Application.Abstractions;
using MizanHukuk.Application.Booking;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Tests;

internal static class TestData
{
    public static readonly DateOnly Today = new(2026, 10, 19); // Pazartesi
    public static readonly DateOnly Tuesday = new(2026, 10, 20);
    public static readonly DateOnly HalfDay = new(2026, 10, 28);
    public static readonly DateOnly Holiday = new(2026, 10, 29);

    public static BookingRules Rules(params TimeRange[] breaks) => new()
    {
        DayStart = new TimeOnly(9, 0),
        DayEnd = new TimeOnly(20, 0),
        SlotDuration = TimeSpan.FromMinutes(30),
        BookingWindowBusinessDays = 12,
        Breaks = breaks,
        ClosedDays = new Dictionary<DateOnly, string> { [Holiday] = "Cumhuriyet Bayramı" },
        HalfDays = new Dictionary<DateOnly, HalfDay> { [HalfDay] = new(new TimeOnly(13, 0), "Arife") },
    };

    public static BookAppointmentRequest ValidRequest(DateOnly? date = null, TimeOnly? time = null) => new(
        PracticeArea: "İş Hukuku",
        MeetingType: MeetingType.Office,
        Date: date ?? Tuesday,
        Time: time ?? new TimeOnly(9, 30),
        FullName: "Ayşe Yılmaz",
        Phone: "0532 000 00 00",
        Email: "ayse@example.com",
        Note: null,
        Consent: true);

    public static PracticeAreaCatalog Catalog() => new(["İş Hukuku", "Aile Hukuku"]);
}

internal sealed class FixedClock(DateOnly today) : IClock
{
    public DateTimeOffset Now => new(today.ToDateTime(new TimeOnly(10, 0)), TimeSpan.FromHours(3));
    public DateOnly Today => today;
}

/// <summary>Gönderilen bildirimleri kaydeder.</summary>
internal sealed class RecordingNotifier : IAppointmentNotifier
{
    public List<Appointment> Notified { get; } = [];
    public List<AppointmentStatus> StatusNotifications { get; } = [];

    /// <summary>Durum e-postasının "gönderilemedi" sonucunu denemek için false yapılır.</summary>
    public bool StatusEmailSucceeds { get; set; } = true;

    /// <summary>"Talebiniz alındı" e-postasının gönderilemediği durumu denemek için false yapılır.</summary>
    public bool RequestEmailSucceeds { get; set; } = true;

    public Task<bool> NotifyRequestedAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        Notified.Add(appointment);
        return Task.FromResult(RequestEmailSucceeds);
    }

    public Task<bool> NotifyStatusChangedAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        StatusNotifications.Add(appointment.Status);
        return Task.FromResult(StatusEmailSucceeds);
    }
}

/// <summary>Testler için bellekte çalışan depo.</summary>
internal sealed class InMemoryAppointmentRepository : IAppointmentRepository
{
    public List<Appointment> Items { get; } = [];

    public Task<IReadOnlySet<SlotKey>> GetTakenSlotsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<SlotKey>>(Items.Where(a => a.IsActive && a.Date >= from && a.Date <= to).Select(a => a.Slot).ToHashSet());

    public Task<bool> TryAddAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        if (Items.Any(a => a.IsActive && a.Slot == appointment.Slot)) return Task.FromResult(false);
        Items.Add(appointment);
        return Task.FromResult(true);
    }

    public Task<Appointment?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(a => a.Id == id));

    public Task<IReadOnlyList<Appointment>> ListFromAsync(DateOnly from, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Appointment>>(Items.Where(a => a.Date >= from).OrderBy(a => a.Date).ThenBy(a => a.Time).ToList());

    public Task<int> DeleteDatedBeforeAsync(DateOnly cutoff, CancellationToken cancellationToken) =>
        Task.FromResult(Items.RemoveAll(a => a.Date < cutoff));

    public Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(!Items.Where(a => a.IsActive).GroupBy(a => a.Slot).Any(group => group.Count() > 1));
}
