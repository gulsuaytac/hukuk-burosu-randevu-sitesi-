namespace MizanHukuk.Domain.Scheduling;

/// <summary>Bir randevu saatinin tekil anahtarı.</summary>
public readonly record struct SlotKey(DateOnly Date, TimeOnly Time);

/// <summary>
/// Hangi gün hangi saatlerin randevuya açık olduğunu hesaplar.
/// Yalnızca kurallara bağlıdır; veritabanı veya saat bilgisi kullanmaz, bu yüzden kolayca test edilir.
/// </summary>
public sealed class SlotCalendar(BookingRules rules)
{
    public TimeSpan SlotDuration => rules.SlotDuration;

    /// <summary>Normal bir iş gününün başlangıç saatleri, örn. 09:00, 09:30 … 19:30.</summary>
    public IReadOnlyList<TimeOnly> DailySlotTimes()
    {
        var times = new List<TimeOnly>();
        var dayEnd = rules.DayEnd.ToTimeSpan();
        for (var start = rules.DayStart.ToTimeSpan(); start + rules.SlotDuration <= dayEnd; start += rules.SlotDuration)
        {
            var end = start + rules.SlotDuration;
            if (!rules.Breaks.Any(pause => pause.Overlaps(start, end)))
                times.Add(TimeOnly.FromTimeSpan(start));
        }
        return times;
    }

    /// <summary>Bir gün için sunulan saatler: hafta sonu ve tatilde boş, yarım günde kısaltılmış.</summary>
    public IReadOnlyList<TimeOnly> SlotTimesFor(DateOnly date)
    {
        if (IsWeekend(date) || ClosedReason(date) is not null) return [];
        var times = DailySlotTimes();
        if (!rules.HalfDays.TryGetValue(date, out var halfDay)) return times;

        var closesAt = halfDay.ClosesAt.ToTimeSpan();
        return times.Where(time => time.ToTimeSpan() + rules.SlotDuration <= closesAt).ToList();
    }

    public bool IsOffered(DateOnly date, TimeOnly time) => SlotTimesFor(date).Contains(time);

    public string? ClosedReason(DateOnly date) => rules.ClosedDays.GetValueOrDefault(date);

    public string? NoteFor(DateOnly date) => rules.HalfDays.TryGetValue(date, out var halfDay) ? halfDay.Note : null;

    /// <summary>Bugünden sonraki (bugün hariç) hafta içi günler.</summary>
    public IReadOnlyList<DateOnly> UpcomingBusinessDays(DateOnly today)
    {
        var days = new List<DateOnly>(rules.BookingWindowBusinessDays);
        for (var day = today.AddDays(1); days.Count < rules.BookingWindowBusinessDays; day = day.AddDays(1))
        {
            if (!IsWeekend(day)) days.Add(day);
        }
        return days;
    }

    private static bool IsWeekend(DateOnly date) => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
}
