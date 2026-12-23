using MizanHukuk.Domain.Scheduling;

namespace MizanHukuk.Domain.Appointments;

public enum AppointmentStatus
{
    Pending,
    Confirmed,
    Cancelled,
}

public enum MeetingType
{
    Office,
    Video,
    Phone,
}

/// <summary>Müvekkil adayının iletişim bilgileri.</summary>
public sealed record ClientContact(string FullName, string Phone, string Email);

/// <summary>Bir randevu talebi. Durumu yalnızca kendi metotlarıyla değişir.</summary>
public sealed class Appointment
{
    public Guid Id { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeOnly Time { get; private set; }
    public string PracticeArea { get; private set; } = string.Empty;
    public MeetingType MeetingType { get; private set; }
    public ClientContact Client { get; private set; } = null!;
    public string? Note { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Appointment() { } // Entity Framework için

    public static Appointment Request(
        SlotKey slot, string practiceArea, MeetingType meetingType, ClientContact client, string? note, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            Date = slot.Date,
            Time = slot.Time,
            PracticeArea = practiceArea,
            MeetingType = meetingType,
            Client = client,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            Status = AppointmentStatus.Pending,
            CreatedAt = createdAt,
        };

    public SlotKey Slot => new(Date, Time);

    public bool IsActive => Status != AppointmentStatus.Cancelled;

    public void ChangeStatus(AppointmentStatus status) => Status = status;

    /// <summary>Müvekkile gösterilen kısa kod, örn. OHB-1020-0930.</summary>
    public string ReferenceCode(string prefix) => $"{prefix}-{Date:MMdd}-{Time:HHmm}";
}
