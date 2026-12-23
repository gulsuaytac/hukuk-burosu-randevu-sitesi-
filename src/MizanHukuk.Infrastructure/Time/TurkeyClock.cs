using MizanHukuk.Application.Abstractions;

namespace MizanHukuk.Infrastructure.Time;

/// <summary>
/// Sunucu hangi ülkede olursa olsun "bugün"ü Türkiye saatine göre hesaplar.
/// "Europe/Istanbul", Türkiye'nin tamamında geçerli saat diliminin standart adıdır.
/// </summary>
internal sealed class TurkeyClock(TimeProvider timeProvider) : IClock
{
    private static readonly TimeZoneInfo TurkeyTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), TurkeyTime);

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);
}
