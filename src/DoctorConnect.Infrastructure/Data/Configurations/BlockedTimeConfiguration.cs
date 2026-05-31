using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class BlockedTimeConfiguration : IEntityTypeConfiguration<BlockedTime>
{
    public void Configure(EntityTypeBuilder<BlockedTime> builder)
    {
        builder.HasKey(bt => bt.Id);
        builder.Property(bt => bt.Id)
            .HasColumnName("BlockedTimeId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(bt => bt.StartUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(bt => bt.EndUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(bt => bt.Reason)
            .HasMaxLength(500);

        builder.Property(bt => bt.Type)
            .HasConversion<int>()
            .HasColumnType("int")
            .HasDefaultValueSql("3"); // 3 = Other

        builder.Property(bt => bt.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(bt => bt.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        // Enforce end > start at the database level
        builder.ToTable(
            "BlockedTimes",
            t => t.HasCheckConstraint(
                "CK_BlockedTimes_EndUtc_AfterStartUtc",
                "[EndUtc] > [StartUtc]"));

        builder.HasOne(bt => bt.Doctor)
            .WithMany()
            .HasForeignKey(bt => bt.DoctorId)
            .HasConstraintName("FK_BlockedTimes_Doctors_DoctorId")
            .OnDelete(DeleteBehavior.Cascade);

        // Primary query pattern: all blocked slots for a doctor within a date range
        builder.HasIndex(bt => new { bt.DoctorId, bt.StartUtc, bt.EndUtc })
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_BlockedTimes_DoctorId_StartUtc_EndUtc");
    }
}
