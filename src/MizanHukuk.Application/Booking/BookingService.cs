using MizanHukuk.Application.Abstractions;
using MizanHukuk.Application.Common;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Application.Booking;

/// <summary>Ziyaretçinin randevu alması.</summary>
public sealed class BookingService(
    IAppointmentRepository repository,
    SlotCalendar calendar,
    PracticeAreaCatalog practiceAreas,
    IAppointmentNotifier notifier,
    IClock clock)
{
    public async Task<Result<BookedAppointment, BookingError>> BookAsync(BookAppointmentRequest request, CancellationToken cancellationToken)
    {
        if (BookingRequestValidator.Validate(request, practiceAreas) is { } validationError) return validationError;

        var slot = new SlotKey(request.Date!.Value, request.Time!.Value);
        if (slot.Date <= clock.Today || !calendar.IsOffered(slot.Date, slot.Time)) return BookingError.SlotUnavailable;

        var client = new ClientContact(request.FullName!.Trim(), request.Phone!.Trim(), request.Email!.Trim());
        var appointment = Appointment.Request(slot, request.PracticeArea!, request.MeetingType, client, request.Note, clock.Now);

        if (!await repository.TryAddAsync(appointment, cancellationToken)) return BookingError.SlotTaken;

        var confirmationEmailSent = await notifier.NotifyRequestedAsync(appointment, cancellationToken);
        return new BookedAppointment(appointment, confirmationEmailSent);
    }
}
