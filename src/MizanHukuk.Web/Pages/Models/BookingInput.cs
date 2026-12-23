using MizanHukuk.Application.Booking;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Web.Presentation;

namespace MizanHukuk.Web.Pages.Models;

public enum BookingField
{
    PracticeArea,
    MeetingType,
    Slot,
    FullName,
    Phone,
    Email,
    Note,
    Consent,
}

/// <summary>Randevu formunun alanları. Doğrulama Application katmanındaki BookingService'tedir.</summary>
public sealed class BookingInput
{
    public string? PracticeArea { get; set; }
    public MeetingType MeetingType { get; set; } = MeetingType.Office;

    /// <summary>"2026-10-20T09:30" biçiminde seçilen saat.</summary>
    public string? Slot { get; set; }

    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Note { get; set; }
    public bool Consent { get; set; }

    /// <summary>Bot tuzağı: gerçek ziyaretçiler görmez ve boş bırakır; dolu gelirse gönderim yok sayılır.</summary>
    public string? Website { get; set; }

    public bool IsLikelyBot => !string.IsNullOrEmpty(Website);

    public BookAppointmentRequest ToRequest()
    {
        var slot = SlotValue.Parse(Slot);
        return new BookAppointmentRequest(PracticeArea, MeetingType, slot?.Date, slot?.Time, FullName, Phone, Email, Note, Consent);
    }
}
