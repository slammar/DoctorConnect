using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id)
            .HasColumnName("ReviewId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(r => r.Rating)
            .IsRequired();

        builder.Property(r => r.Comment).HasMaxLength(2000);
        builder.Property(r => r.IsVerified).HasDefaultValue(false);
        builder.Property(r => r.IsReported).HasDefaultValue(false);
        builder.Property(r => r.ModerationNote).HasMaxLength(500);
        builder.Property(r => r.IsDeleted).HasDefaultValue(false);

        builder.Property(r => r.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        builder.HasOne(r => r.Doctor)
            .WithMany(d => d.Reviews)
            .HasForeignKey(r => r.DoctorId)
            .HasConstraintName("FK_Reviews_Doctors_DoctorId")
            .OnDelete(DeleteBehavior.Restrict);

        // PatientId → Users.UserId (not Patients.Id)
        builder.HasOne(r => r.Patient)
            .WithMany()
            .HasForeignKey(r => r.PatientId)
            .HasConstraintName("FK_Reviews_Users_PatientId")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Appointment)
            .WithMany()
            .HasForeignKey(r => r.AppointmentId)
            .HasConstraintName("FK_Reviews_Appointments_AppointmentId")
            .OnDelete(DeleteBehavior.Restrict);

        // One review per appointment (patient can't review the same appointment twice)
        builder.HasIndex(r => r.AppointmentId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_Reviews_AppointmentId_Unique");

        builder.HasIndex(r => r.DoctorId)
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_Reviews_DoctorId");

        builder.ToTable(
            "Reviews",
            t => t.HasCheckConstraint("CK_Reviews_Rating_Range", "[Rating] BETWEEN 1 AND 5"));
    }
}
