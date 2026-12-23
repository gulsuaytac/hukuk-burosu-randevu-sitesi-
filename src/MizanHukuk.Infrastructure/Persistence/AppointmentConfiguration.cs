using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MizanHukuk.Domain.Appointments;

namespace MizanHukuk.Infrastructure.Persistence;

internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");
        builder.HasKey(appointment => appointment.Id);
        builder.Ignore(appointment => appointment.Slot);
        builder.Ignore(appointment => appointment.IsActive);

        builder.Property(appointment => appointment.PracticeArea).HasMaxLength(AppointmentLimits.PracticeArea).IsRequired();
        builder.Property(appointment => appointment.Note).HasMaxLength(AppointmentLimits.Note);
        builder.Property(appointment => appointment.MeetingType).HasConversion<string>().HasMaxLength(20);
        builder.Property(appointment => appointment.Status).HasConversion<string>().HasMaxLength(20);

        builder.ComplexProperty(appointment => appointment.Client, client =>
        {
            client.Property(contact => contact.FullName).HasColumnName("ClientName").HasMaxLength(AppointmentLimits.FullName).IsRequired();
            client.Property(contact => contact.Phone).HasColumnName("ClientPhone").HasMaxLength(AppointmentLimits.Phone).IsRequired();
            client.Property(contact => contact.Email).HasColumnName("ClientEmail").HasMaxLength(AppointmentLimits.Email).IsRequired();
        });

        // Aynı saate iki aktif randevu yazılamaz: çift rezervasyonu veritabanı seviyesinde engeller.
        builder.HasIndex(appointment => new { appointment.Date, appointment.Time })
            .IsUnique()
            .HasFilter($"\"Status\" <> '{nameof(AppointmentStatus.Cancelled)}'");
    }
}
