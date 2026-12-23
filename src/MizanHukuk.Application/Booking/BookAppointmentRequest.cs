using MizanHukuk.Domain.Appointments;

namespace MizanHukuk.Application.Booking;

/// <summary>Randevu formundan gelen talep.</summary>
public sealed record BookAppointmentRequest(
    string? PracticeArea,
    MeetingType MeetingType,
    DateOnly? Date,
    TimeOnly? Time,
    string? FullName,
    string? Phone,
    string? Email,
    string? Note,
    bool Consent);

public enum BookingError
{
    PracticeAreaRequired,
    MeetingTypeInvalid,
    SlotRequired,
    SlotUnavailable,
    SlotTaken,
    NameRequired,
    PhoneInvalid,
    EmailInvalid,
    InputTooLong,
    ConsentRequired,
}
