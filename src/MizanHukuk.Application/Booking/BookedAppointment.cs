using MizanHukuk.Domain.Appointments;

namespace MizanHukuk.Application.Booking;

/// <summary>Başarılı randevu talebinin sonucu.</summary>
/// <param name="ConfirmationEmailSent">
/// Danışana "talebiniz alındı" e-postası gerçekten gönderildi mi? Gönderilmediyse ekranda e-postadan söz edilmez.
/// </param>
public sealed record BookedAppointment(Appointment Appointment, bool ConfirmationEmailSent);
