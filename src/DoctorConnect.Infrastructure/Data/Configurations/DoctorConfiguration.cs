using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        // ── PK ───────────────────────────────────────────────────────────────
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id)
            .HasColumnName("DoctorId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        // ── License number ────────────────────────────────────────────────────
        builder.Property(d => d.LicenseNumber)
            .IsRequired()
            .HasMaxLength(50)
            .UseCollation("Latin1_General_CI_AI");

        builder.HasIndex(d => d.LicenseNumber)
            .IsUnique()
            .HasDatabaseName("UX_Doctors_LicenseNumber"); // UX prefix = unique index convention

        // ── Text properties ───────────────────────────────────────────────────
        builder.Property(d => d.Biography)
            .HasMaxLength(2000);

        builder.Property(d => d.ClinicName)
            .HasMaxLength(200);

        builder.Property(d => d.ClinicAddress)
            .HasMaxLength(500);

        builder.Property(d => d.City)
            .HasMaxLength(100)
            .UseCollation("Latin1_General_CI_AI"); // city search is case/accent insensitive

        // ── Numeric properties ────────────────────────────────────────────────
        builder.Property(d => d.ConsultationFee)
            .HasColumnType("decimal(10, 3)"); // Tunisian Dinar has 3 decimal places

        // Rating 0.00–5.00 — stored as decimal for exact comparison (not float)
        builder.Property(d => d.Rating)
            .HasColumnType("decimal(3, 2)")
            .HasDefaultValue(0m);

        builder.Property(d => d.ConsultationDurationMinutes)
            .HasDefaultValue(30);

        // ── Enums stored as INT ───────────────────────────────────────────────
        builder.Property(d => d.SubscriptionTier)
            .HasColumnType("int")
            .HasDefaultValue(SubscriptionTier.Free)
            .HasConversion<int>();
           

        // ── Flags ─────────────────────────────────────────────────────────────
        builder.Property(d => d.IsAvailable)
            .HasDefaultValue(true);

        builder.Property(d => d.IsVerified)
            .HasDefaultValue(false);

        builder.Property(d => d.RejectionNote)
            .HasMaxLength(500);

        builder.Property(d => d.VerifiedAt);  // nullable DateTime — no default

        builder.Property(d => d.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(d => d.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        // ── Relationships ──────────────────────────────────────────────────────
        builder.HasOne(d => d.User)
            .WithOne(u => u.Doctor)
            .HasForeignKey<Doctor>(d => d.UserId)
            .HasConstraintName("FK_Doctors_Users_UserId")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.Specialty)
            .WithMany(s => s.Doctors)
            .HasForeignKey(d => d.SpecialtyId)
            .HasConstraintName("FK_Doctors_Specialties_SpecialtyId")
            .OnDelete(DeleteBehavior.Restrict); // never cascade-delete a specialty

        // ── Indexes ───────────────────────────────────────────────────────────

        // City-based doctor search (most common filter after specialty)
        builder.HasIndex(d => d.City)
            .HasFilter("[City] IS NOT NULL AND [IsDeleted] = 0")
            .HasDatabaseName("IX_Doctors_City");

        // Specialty filter — very frequent in search/browse
        builder.HasIndex(d => d.SpecialtyId)
            .HasDatabaseName("IX_Doctors_SpecialtyId");

        // Composite: specialty + city (covers the main search query)
        builder.HasIndex(d => new { d.SpecialtyId, d.City })
            .HasFilter("[IsDeleted] = 0 AND [IsAvailable] = 1")
            .HasDatabaseName("IX_Doctors_SpecialtyId_City");

        // Verified + available — admin dashboard and priority listing
        builder.HasIndex(d => new { d.IsVerified, d.IsAvailable, d.SubscriptionTier })
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_Doctors_IsVerified_IsAvailable_SubscriptionTier");

        // ── Table ─────────────────────────────────────────────────────────────
        builder.ToTable("Doctors");
    }
}
