using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .HasColumnName("SettingId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(s => s.Key).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Category).IsRequired().HasMaxLength(100);
        builder.Property(s => s.DataType).IsRequired().HasMaxLength(50);
        builder.Property(s => s.Value).HasMaxLength(4000);
        builder.Property(s => s.Description).HasMaxLength(500);
        builder.Property(s => s.UpdatedAt)
            .HasColumnType("datetime2")
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        builder.HasIndex(s => s.Key).IsUnique().HasDatabaseName("IX_SystemSettings_Key");
        builder.HasIndex(s => s.Category).HasDatabaseName("IX_SystemSettings_Category");

        builder.ToTable("SystemSettings");
    }
}
