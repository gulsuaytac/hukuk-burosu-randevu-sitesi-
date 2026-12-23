using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Application.Abstractions;

/// <summary>Randevuların kalıcı olarak saklandığı yer. Uygulaması Infrastructure katmanındadır.</summary>
public interface IAppointmentRepository
{
    /// <summary>Verilen tarih aralığında iptal edilmemiş randevuların saatleri.</summary>
    Task<IReadOnlySet<SlotKey>> GetTakenSlotsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>Randevuyu ekler. Saat o sırada başkası tarafından alındıysa <c>false</c> döner.</summary>
    Task<bool> TryAddAsync(Appointment appointment, CancellationToken cancellationToken);

    Task<Appointment?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Verilen tarihten itibaren tüm randevular, tarih ve saat sırasıyla.</summary>
    Task<IReadOnlyList<Appointment>> ListFromAsync(DateOnly from, CancellationToken cancellationToken);

    /// <summary>Randevu tarihi verilen günden önce olan tüm kayıtları kalıcı olarak siler; silinen sayıyı döner.</summary>
    Task<int> DeleteDatedBeforeAsync(DateOnly cutoff, CancellationToken cancellationToken);

    /// <summary>Değişiklikleri kaydeder. Aynı saatte iki aktif randevu oluşacaksa hiçbir şey yazmaz ve <c>false</c> döner.</summary>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken);
}
