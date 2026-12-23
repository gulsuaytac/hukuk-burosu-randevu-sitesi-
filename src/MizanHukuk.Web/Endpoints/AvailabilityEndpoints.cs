using MizanHukuk.Application.Availability;
using MizanHukuk.Web.Presentation;

namespace MizanHukuk.Web.Endpoints;

/// <summary>
/// GET /api/availability — önümüzdeki günlerin boş/dolu saatleri.
/// Randevu sayfası bunu periyodik olarak çağırıp başkasının aldığı saatleri kapatır.
/// </summary>
public static class AvailabilityEndpoints
{
    public sealed record SlotDto(string Value, string Time, bool Free);
    public sealed record DayDto(string Date, bool Bookable, IReadOnlyList<SlotDto> Slots);

    public static IEndpointRouteBuilder MapAvailabilityApi(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/availability", async (AvailabilityService availability, CancellationToken cancellationToken) =>
        {
            var days = await availability.GetUpcomingAsync(cancellationToken);
            return Results.Ok(days.Select(ToDto));
        });
        return app;
    }

    private static DayDto ToDto(DayAvailability day) => new(
        day.Date.ToString("yyyy-MM-dd"),
        day.IsBookable,
        day.Slots.Select(slot => new SlotDto(SlotValue.From(day.Date, slot.Time), Labels.Time(slot.Time), slot.IsFree)).ToList());
}
