using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id)
            .HasColumnName("NotificationId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(n => n.Type).HasConversion<int>().HasColumnType("int");
        builder.Property(n => n.Channel).HasConversion<int>().HasColumnType("int");

        builder.Property(n => n.Message).HasMaxLength(2000).IsRequired();
        builder.Property(n => n.FailureReason).HasMaxLength(1000);

        builder.Property(n => n.IsSent).HasDefaultValue(false);
        builder.Property(n => n.IsRead).HasDefaultValue(false);
        builder.Property(n => n.ReadAt).HasColumnType("datetime2");
        builder.Property(n => n.RetryCount).HasDefaultValue(0);
        builder.Property(n => n.IsDeleted).HasDefaultValue(false);

        builder.Property(n => n.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        builder.HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .HasConstraintName("FK_Notifications_Users_UserId")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(n => n.Appointment)
            .WithMany()
            .HasForeignKey(n => n.AppointmentId)
            .HasConstraintName("FK_Notifications_Appointments_AppointmentId")
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(n => new { n.UserId, n.IsRead })
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_Notifications_UserId_IsRead");

        builder.HasIndex(n => new { n.IsSent, n.RetryCount })
            .HasFilter("[IsDeleted] = 0 AND [IsSent] = 0")
            .HasDatabaseName("IX_Notifications_Pending");

        builder.ToTable("Notifications");
    }
}
