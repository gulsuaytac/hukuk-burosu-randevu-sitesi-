using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Tests;

public sealed class SlotCalendarTests
{
    private readonly SlotCalendar _calendar = new(TestData.Rules());

    [Fact]
    public void Is_gunu_09_00_ile_20_00_arasinda_30_dakikalik_22_saat_uretir()
    {
        var times = _calendar.DailySlotTimes();

        Assert.Equal(22, times.Count);
        Assert.Equal(new TimeOnly(9, 0), times[0]);
        Assert.Equal(new TimeOnly(19, 30), times[^1]);
    }

    [Fact]
    public void Ara_saatleri_listeden_cikarilir()
    {
        var calendar = new SlotCalendar(TestData.Rules(new TimeRange(new TimeOnly(12, 30), new TimeOnly(13, 30))));
        var times = calendar.DailySlotTimes();

        Assert.DoesNotContain(new TimeOnly(12, 30), times);
        Assert.DoesNotContain(new TimeOnly(13, 0), times);
        Assert.Contains(new TimeOnly(13, 30), times);
    }

    [Fact]
    public void Tatil_gununde_saat_sunulmaz() => Assert.Empty(_calendar.SlotTimesFor(TestData.Holiday));

    [Fact]
    public void Yarim_gunde_kapanis_saatinden_sonrasi_sunulmaz() =>
        Assert.Equal(new TimeOnly(12, 30), _calendar.SlotTimesFor(TestData.HalfDay)[^1]);

    [Fact]
    public void Hafta_sonu_randevu_gunlerine_dahil_edilmez()
    {
        var friday = new DateOnly(2026, 10, 23);
        var days = _calendar.UpcomingBusinessDays(friday);

        Assert.Equal(new DateOnly(2026, 10, 26), days[0]);
        Assert.DoesNotContain(days, day => day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
        Assert.Equal(12, days.Count);
    }
}
