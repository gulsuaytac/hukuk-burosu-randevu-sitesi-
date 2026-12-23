using System.Globalization;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Web.Presentation;

/// <summary>Formdaki saat seçiminin metin biçimi: "2026-10-20T09:30".</summary>
public static class SlotValue
{
    private const string Format = "yyyy-MM-dd'T'HH:mm";

    public static string From(DateOnly date, TimeOnly time) => From(new SlotKey(date, time));

    public static string From(SlotKey slot) =>
        slot.Date.ToDateTime(slot.Time).ToString(Format, CultureInfo.InvariantCulture);

    public static SlotKey? Parse(string? value) =>
        DateTime.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? new SlotKey(DateOnly.FromDateTime(parsed), TimeOnly.FromDateTime(parsed))
            : null;
}
