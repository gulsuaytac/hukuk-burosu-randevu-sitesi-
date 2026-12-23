using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MizanHukuk.Application.Abstractions;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Infrastructure.Persistence;

internal sealed class EfAppointmentRepository(AppDbContext db) : IAppointmentRepository
{
    private IQueryable<Appointment> Active =>
        db.Appointments.Where(appointment => appointment.Status != AppointmentStatus.Cancelled);

    public async Task<IReadOnlySet<SlotKey>> GetTakenSlotsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var taken = await Active
            .Where(appointment => appointment.Date >= from && appointment.Date <= to)
            .Select(appointment => new { appointment.Date, appointment.Time })
            .ToListAsync(cancellationToken);
        return taken.Select(slot => new SlotKey(slot.Date, slot.Time)).ToHashSet();
    }

    public async Task<bool> TryAddAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        var isTaken = await Active.AnyAsync(
            existing => existing.Date == appointment.Date && existing.Time == appointment.Time, cancellationToken);
        if (isTaken) return false;

        db.Appointments.Add(appointment);
        // Kontrol ile kayıt arasında başka biri aynı saati alırsa benzersiz indeks bunu yakalar.
        return await TrySaveChangesAsync(cancellationToken);
    }

    public Task<Appointment?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Appointments.FirstOrDefaultAsync(appointment => appointment.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Appointment>> ListFromAsync(DateOnly from, CancellationToken cancellationToken) =>
        await db.Appointments
            .Where(appointment => appointment.Date >= from)
            .OrderBy(appointment => appointment.Date)
            .ThenBy(appointment => appointment.Time)
            .ToListAsync(cancellationToken);

    public Task<int> DeleteDatedBeforeAsync(DateOnly cutoff, CancellationToken cancellationToken) =>
        db.Appointments.Where(appointment => appointment.Date < cutoff).ExecuteDeleteAsync(cancellationToken);

    public async Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsUniqueSlotViolation(exception))
        {
            db.ChangeTracker.Clear(); // yazılamayan değişiklikleri unut, sonraki işlemleri etkilemesin
            return false;
        }
    }

    // Yalnızca "aynı saat" çakışması yakalanır; disk dolu gibi diğer hatalar olduğu gibi yukarı iletilir.
    private static bool IsUniqueSlotViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraintError };

    private const int SqliteUniqueConstraintError = 2067; // SQLITE_CONSTRAINT_UNIQUE
}
