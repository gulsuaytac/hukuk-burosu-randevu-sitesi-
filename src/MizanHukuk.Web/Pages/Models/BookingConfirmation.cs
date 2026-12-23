using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MizanHukuk.Application.Booking;
using MizanHukuk.Web.Presentation;

namespace MizanHukuk.Web.Pages.Models;

/// <summary>Randevu alındıktan sonra onay sayfasında gösterilen özet (kişisel veri adresi çubuğuna yazılmaz).</summary>
/// <param name="ConfirmationEmailSent">Danışana e-posta gerçekten gittiyse true; gitmediyse sayfa e-postadan söz etmez.</param>
public sealed record BookingConfirmation(
    string ReferenceCode, string DateText, string TimeText, string PracticeArea, string MeetingLabel, string Phone, bool ConfirmationEmailSent)
{
    private const string TempDataKey = "BookingConfirmation";

    public static BookingConfirmation From(BookedAppointment booked, string referencePrefix, TimeSpan duration)
    {
        var appointment = booked.Appointment;
        return new(
            appointment.ReferenceCode(referencePrefix),
            Labels.LongDate(appointment.Date),
            Labels.TimeRange(appointment.Time, duration),
            appointment.PracticeArea,
            Labels.MeetingTypeName(appointment.MeetingType),
            appointment.Client.Phone,
            booked.ConfirmationEmailSent);
    }

    public void SaveTo(ITempDataDictionary tempData) => tempData[TempDataKey] = JsonSerializer.Serialize(this);

    public static BookingConfirmation? ReadFrom(ITempDataDictionary tempData) =>
        tempData[TempDataKey] is string json ? JsonSerializer.Deserialize<BookingConfirmation>(json) : null;
}
