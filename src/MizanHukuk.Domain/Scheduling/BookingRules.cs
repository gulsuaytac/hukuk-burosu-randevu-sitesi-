namespace MizanHukuk.Domain.Scheduling;

/// <summary>Gün içinde randevu verilmeyen ara (örn. öğle arası).</summary>
public sealed record TimeRange(TimeOnly From, TimeOnly To)
{
    public bool Overlaps(TimeSpan start, TimeSpan end) => start < To.ToTimeSpan() && end > From.ToTimeSpan();
}

/// <summary>Erken kapanılan gün (örn. arife).</summary>
public sealed record HalfDay(TimeOnly ClosesAt, string Note);

/// <summary>Büronun randevu kuralları: çalışma saatleri, görüşme süresi, tatiller.</summary>
public sealed class BookingRules
{
    public required TimeOnly DayStart { get; init; }
    public required TimeOnly DayEnd { get; init; }
    public required TimeSpan SlotDuration { get; init; }
    public int BookingWindowBusinessDays { get; init; } = 12;
    public IReadOnlyList<TimeRange> Breaks { get; init; } = [];
    public IReadOnlyDictionary<DateOnly, string> ClosedDays { get; init; } = new Dictionary<DateOnly, string>();
    public IReadOnlyDictionary<DateOnly, HalfDay> HalfDays { get; init; } = new Dictionary<DateOnly, HalfDay>();
}
