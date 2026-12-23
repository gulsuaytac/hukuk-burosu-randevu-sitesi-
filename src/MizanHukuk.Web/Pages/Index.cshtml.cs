using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using MizanHukuk.Application.Availability;
using MizanHukuk.Application.Booking;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Pages.Models;
using MizanHukuk.Web.Presentation;

namespace MizanHukuk.Web.Pages;

public sealed class IndexModel(
    AvailabilityService availability,
    BookingService booking,
    PracticeAreaCatalog catalog,
    SlotCalendar calendar,
    IOptions<FirmOptions> firmOptions,
    IOptions<BookingOptions> bookingOptions,
    IOptions<PracticeAreaOptions> practiceAreaOptions) : PageModel
{
    [BindProperty]
    public BookingInput Input { get; set; } = new();

    public IReadOnlyList<DayAvailability> Days { get; private set; } = [];
    public DateOnly? ActiveDay { get; private set; }
    public string? ErrorMessage { get; private set; }

    /// <summary>Hatanın ait olduğu form alanı; sayfada o alan işaretlenir ve imleç oraya taşınır.</summary>
    public BookingField? ErrorField { get; private set; }

    public bool IsInvalid(BookingField field) => ErrorField == field;

    public FirmOptions Firm => firmOptions.Value;
    public BookingOptions Booking => bookingOptions.Value;
    public IReadOnlyList<PracticeAreaItem> PracticeAreas => practiceAreaOptions.Value.Items;
    public IReadOnlyList<string> BookableAreas => catalog.Names;
    public TimeSpan SlotDuration => calendar.SlotDuration;

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAvailabilityAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (Input.IsLikelyBot) return RedirectToPage();

        var result = await booking.BookAsync(Input.ToRequest(), cancellationToken);
        if (result.IsSuccess)
        {
            BookingConfirmation.From(result.Value!, Firm.ReferencePrefix, SlotDuration).SaveTo(TempData); // e-posta durumu dahil
            return RedirectToPage("/Randevu/Onay");
        }

        ErrorMessage = Labels.BookingErrorMessage(result.Error!.Value);
        ErrorField = BookingFieldFor(result.Error.Value);
        if (result.Error is BookingError.SlotTaken or BookingError.SlotUnavailable) Input.Slot = null;
        await LoadAvailabilityAsync(cancellationToken);
        return Page();
    }

    private static BookingField BookingFieldFor(BookingError error) => error switch
    {
        BookingError.PracticeAreaRequired => BookingField.PracticeArea,
        BookingError.MeetingTypeInvalid => BookingField.MeetingType,
        BookingError.SlotRequired or BookingError.SlotUnavailable or BookingError.SlotTaken => BookingField.Slot,
        BookingError.NameRequired => BookingField.FullName,
        BookingError.PhoneInvalid => BookingField.Phone,
        BookingError.EmailInvalid => BookingField.Email,
        BookingError.InputTooLong => BookingField.Note,
        _ => BookingField.Consent,
    };

    /// <summary>Google'ın büroyu bir hukuk hizmeti olarak tanıması için schema.org verisi (JSON-LD).</summary>
    public string StructuredDataJson() => JsonSerializer.Serialize(new Dictionary<string, object?>
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "LegalService",
        ["name"] = Firm.Name,
        ["url"] = SiteUrl.Base(HttpContext, Firm),
        ["image"] = SiteUrl.Absolute(HttpContext, Firm, "/og-image.png"),
        ["telephone"] = Firm.PhoneDisplay,
        ["email"] = Firm.Email,
        ["areaServed"] = "TR",
        ["knowsLanguage"] = "tr",
        ["employee"] = new Dictionary<string, string> { ["@type"] = "Person", ["name"] = Firm.LawyerName, ["jobTitle"] = "Avukat" },
        ["openingHours"] = $"Mo-Fr {Booking.DayStart}-{Booking.DayEnd}",
        ["address"] = Firm.HasAddress ? new Dictionary<string, string> { ["@type"] = "PostalAddress", ["streetAddress"] = Firm.Address, ["addressCountry"] = "TR" } : null,
    }.Where(entry => entry.Value is not null).ToDictionary());

    public bool IsSelected(DateOnly date, TimeOnly time) => Input.Slot == SlotValue.From(date, time);

    private async Task LoadAvailabilityAsync(CancellationToken cancellationToken)
    {
        Days = await availability.GetUpcomingAsync(cancellationToken);

        var selected = SlotValue.Parse(Input.Slot);
        var selectedIsFree = selected is { } slot && Days.Any(day => day.Date == slot.Date && day.Slots.Any(s => s.Time == slot.Time && s.IsFree));
        if (!selectedIsFree) Input.Slot = null;

        ActiveDay = selectedIsFree ? selected!.Value.Date : Days.FirstOrDefault(day => day.IsBookable)?.Date;
    }
}
