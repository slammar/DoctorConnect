using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        // ── PK ───────────────────────────────────────────────────────────────
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id)
            .HasColumnName("AppointmentId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        // ── Date & Time columns ────────────────────────────────────────────────
        // DateOnly → SQL Server 'date' column (no time component — cleaner queries)
        builder.Property(a => a.AppointmentDate)
            .HasColumnType("date")
            .IsRequired();

        // TimeOnly → SQL Server 'time(0)' — precision 0 (seconds only, no fractions)
        builder.Property(a => a.StartTime)
            .HasColumnType("time(0)")
            .IsRequired();

        builder.Property(a => a.EndTime)
            .HasColumnType("time(0)")
            .IsRequired();

        // ── Status stored as INT ──────────────────────────────────────────────
        // INT comparison is ~3× faster than nvarchar for status range queries.
        builder.Property(a => a.Status)
            .HasConversion<int>()
            .HasColumnType("int")
            .HasDefaultValueSql("0"); // 0 = Pending; SQL default avoids EF enum/int mismatch

        // ── Text fields ───────────────────────────────────────────────────────
        builder.Property(a => a.ReasonForVisit)
            .HasMaxLength(500);

        builder.Property(a => a.Notes)
            .HasMaxLength(2000);

        builder.Property(a => a.CancellationReason)
            .HasMaxLength(500);

        builder.Property(a => a.MeetingLink)
            .HasMaxLength(500);

        // ── Fee ───────────────────────────────────────────────────────────────
        builder.Property(a => a.Fee)
            .HasColumnType("decimal(10, 3)");

        // ── Flags ─────────────────────────────────────────────────────────────
        builder.Property(a => a.IsFirstVisit).HasDefaultValue(false);
        builder.Property(a => a.IsVirtual).HasDefaultValue(false);
        builder.Property(a => a.IsPaid).HasDefaultValue(false);
        builder.Property(a => a.IsDeleted).HasDefaultValue(false);

        builder.Property(a => a.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        // ── Concurrency token ─────────────────────────────────────────────────
        // rowversion = auto-incremented 8-byte binary, updated by SQL Server on
        // every row modification. EF throws DbUpdateConcurrencyException on conflict.
        builder.Property(a => a.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken()
            .HasColumnName("RowVersion");

        // ── Relationships ─────────────────────────────────────────────────────

        // Patient: Appointment.PatientId → Users.UserId
        // No cascade delete — an appointment is historical data even if the user leaves.
        builder.HasOne(a => a.Patient)
            .WithMany()
            .HasForeignKey(a => a.PatientId)
            .HasConstraintName("FK_Appointments_Users_PatientId")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId)
            .HasConstraintName("FK_Appointments_Doctors_DoctorId")
            .OnDelete(DeleteBehavior.Restrict);

        // ── Indexes ───────────────────────────────────────────────────────────

        // DoctorId + AppointmentDate — the primary scheduling query:
        //   "all appointments for doctor X on date Y"
        // Covering index includes Status and StartTime to avoid key lookups.
        builder.HasIndex(a => new { a.DoctorId, a.AppointmentDate })
            .IncludeProperties(a => new { a.StartTime, a.EndTime, a.Status })
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_Appointments_DoctorId_AppointmentDate");

        // Status — dashboard queries: "all pending appointments", "today's confirmed"
        builder.HasIndex(a => a.Status)
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_Appointments_Status");

        // PatientId — patient history: "all appointments for patient X"
        builder.HasIndex(a => a.PatientId)
            .HasDatabaseName("IX_Appointments_PatientId");

        // Composite: DoctorId + AppointmentDate + Status — conflict detection query
        builder.HasIndex(a => new { a.DoctorId, a.AppointmentDate, a.Status })
            .HasFilter("[IsDeleted] = 0 AND [Status] <> 2 AND [Status] <> 4") // exclude Cancelled (2), NoShow (4)
            .HasDatabaseName("IX_Appointments_DoctorId_AppointmentDate_Status");

        // ── Table ─────────────────────────────────────────────────────────────
        builder.ToTable(
            "Appointments",
            t => t.HasCheckConstraint(
                "CK_Appointments_EndTime_AfterStartTime",
                "[EndTime] > [StartTime]"));
    }
}
