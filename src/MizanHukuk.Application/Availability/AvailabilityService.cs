using MizanHukuk.Application.Abstractions;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Application.Availability;

public sealed record SlotAvailability(TimeOnly Time, bool IsFree);

public sealed record DayAvailability(DateOnly Date, string? ClosedReason, string? Note, IReadOnlyList<SlotAvailability> Slots)
{
    public bool IsBookable => ClosedReason is null && Slots.Any(slot => slot.IsFree);
}

/// <summary>Önümüzdeki iş günlerinde hangi saatlerin boş olduğunu hesaplar.</summary>
public sealed class AvailabilityService(IAppointmentRepository repository, SlotCalendar calendar, IClock clock)
{
    public async Task<IReadOnlyList<DayAvailability>> GetUpcomingAsync(CancellationToken cancellationToken)
    {
        var days = calendar.UpcomingBusinessDays(clock.Today);
        var taken = await repository.GetTakenSlotsAsync(days[0], days[^1], cancellationToken);

        return days
            .Select(date => new DayAvailability(
                date,
                calendar.ClosedReason(date),
                calendar.NoteFor(date),
                calendar.SlotTimesFor(date).Select(time => new SlotAvailability(time, !taken.Contains(new SlotKey(date, time)))).ToList()))
            .ToList();
    }
}
