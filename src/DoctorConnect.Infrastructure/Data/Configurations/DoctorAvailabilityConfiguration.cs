using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class DoctorAvailabilityConfiguration : IEntityTypeConfiguration<DoctorAvailability>
{
    public void Configure(EntityTypeBuilder<DoctorAvailability> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id)
            .HasColumnName("DoctorAvailabilityId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(a => a.StartTime)
            .HasColumnType("time(0)")
            .IsRequired();

        builder.Property(a => a.EndTime)
            .HasColumnType("time(0)")
            .IsRequired();

        builder.Property(a => a.DayOfWeek)
            .HasConversion<int>()
            .HasColumnType("tinyint"); // 0–6, tinyint saves space in high-volume tables

        builder.Property(a => a.IsActive)
            .HasDefaultValue(true);

        builder.Property(a => a.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(a => a.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        builder.HasOne(a => a.Doctor)
            .WithMany(d => d.Availabilities)
            .HasForeignKey(a => a.DoctorId)
            .HasConstraintName("FK_DoctorAvailabilities_Doctors_DoctorId")
            .OnDelete(DeleteBehavior.Cascade);

        // A doctor cannot have duplicate slots for the same day + time range
        builder.HasIndex(a => new { a.DoctorId, a.DayOfWeek, a.StartTime })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [IsActive] = 1")
            .HasDatabaseName("UX_DoctorAvailabilities_DoctorId_Day_StartTime");

        builder.ToTable(
            "DoctorAvailabilities",
            t => t.HasCheckConstraint(
                "CK_DoctorAvailabilities_EndTime_AfterStartTime",
                "[EndTime] > [StartTime]"));
    }
}
