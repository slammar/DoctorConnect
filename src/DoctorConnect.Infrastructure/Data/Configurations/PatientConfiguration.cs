using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        // ── PK ───────────────────────────────────────────────────────────────
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id)
            .HasColumnName("PatientId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        // ── Optional scalar properties ────────────────────────────────────────
        builder.Property(p => p.BloodType)
            .HasMaxLength(5);

        builder.Property(p => p.Allergies)
            .HasMaxLength(1000);

        builder.Property(p => p.ChronicConditions)
            .HasMaxLength(1000);

        builder.Property(p => p.EmergencyContactName)
            .HasMaxLength(100);

        builder.Property(p => p.EmergencyContactPhone)
            .HasMaxLength(20);

        builder.Property(p => p.InsuranceProvider)
            .HasMaxLength(200);

        builder.Property(p => p.InsuranceNumber)
            .HasMaxLength(100);

        builder.Property(p => p.MedicalHistory)
            .HasMaxLength(2000);

        // ── Audit / flags ─────────────────────────────────────────────────────
        builder.Property(p => p.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        builder.Property(p => p.IsDeleted)
            .HasDefaultValue(false);

        // ── Relationships ─────────────────────────────────────────────────────
        builder.HasOne(p => p.User)
            .WithOne(u => u.Patient)
            .HasForeignKey<Patient>(p => p.UserId)
            .HasConstraintName("FK_Patients_Users_UserId")
            .OnDelete(DeleteBehavior.Cascade);

        // ── Table ─────────────────────────────────────────────────────────────
        builder.ToTable("Patients");
    }
}
