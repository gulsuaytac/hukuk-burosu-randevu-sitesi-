using System.Net.Mail;
using MizanHukuk.Domain.Appointments;

namespace MizanHukuk.Application.Booking;

/// <summary>Randevu talebinin biçimsel kontrolü. İlk hatanın kodunu döner.</summary>
internal static class BookingRequestValidator
{
    private const int MinNameLength = 3;
    private const int MinPhoneDigits = 10;

    public static BookingError? Validate(BookAppointmentRequest request, PracticeAreaCatalog practiceAreas)
    {
        if (!practiceAreas.Contains(request.PracticeArea)) return BookingError.PracticeAreaRequired;
        if (!Enum.IsDefined(request.MeetingType)) return BookingError.MeetingTypeInvalid;
        if (request.Date is null || request.Time is null) return BookingError.SlotRequired;
        if ((request.FullName?.Trim().Length ?? 0) < MinNameLength) return BookingError.NameRequired;
        if ((request.Phone?.Count(char.IsDigit) ?? 0) < MinPhoneDigits) return BookingError.PhoneInvalid;
        if (!IsEmail(request.Email)) return BookingError.EmailInvalid;
        if (IsTooLong(request)) return BookingError.InputTooLong;
        if (!request.Consent) return BookingError.ConsentRequired;
        return null;
    }

    private static bool IsEmail(string? value) =>
        !string.IsNullOrWhiteSpace(value) && MailAddress.TryCreate(value.Trim(), out var address) && address.Host.Contains('.');

    private static bool IsTooLong(BookAppointmentRequest request) =>
        Exceeds(request.FullName, AppointmentLimits.FullName)
        || Exceeds(request.Phone, AppointmentLimits.Phone)
        || Exceeds(request.Email, AppointmentLimits.Email)
        || Exceeds(request.Note, AppointmentLimits.Note);

    private static bool Exceeds(string? value, int maxLength) => (value?.Trim().Length ?? 0) > maxLength;
}
