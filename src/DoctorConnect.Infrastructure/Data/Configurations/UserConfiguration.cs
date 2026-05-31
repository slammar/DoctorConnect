using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // ── PK ───────────────────────────────────────────────────────────────
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id)
            .HasColumnName("UserId")           // DB column name requested
            .HasDefaultValueSql("NEWSEQUENTIALID()");  // perf: clustered index friendly

        // ── Required scalar properties ────────────────────────────────────────
        builder.Property(u => u.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.LastName)
            .IsRequired()
            .HasMaxLength(100);

        // Email is optional for patients (phone-only registration).
        // IsRequired() is NOT set — EF treats string? as nullable automatically.
        builder.Property(u => u.Email)
            .HasMaxLength(256)
            .UseCollation("Latin1_General_CI_AI"); // case-insensitive, accent-insensitive

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(512);

        // ── Optional scalar properties ────────────────────────────────────────
        builder.Property(u => u.PhoneNumber)
            .HasMaxLength(20);

        builder.Property(u => u.ProfilePictureUrl)
            .HasMaxLength(1000);

        builder.Property(u => u.Address)
            .HasMaxLength(500);

        builder.Property(u => u.City)
            .HasMaxLength(100);

        builder.Property(u => u.NotificationPreferencesJson)
            .HasMaxLength(4000);

        builder.Property(u => u.RefreshToken)
            .HasMaxLength(512);

        // Nullable — null when no active session
        builder.Property(u => u.RefreshTokenIssuedAt)
            .HasColumnType("datetime2");


        // ── Enums stored as INT (explicit — guards against future string migration) ─
        builder.Property(u => u.Role)
            .HasConversion<int>()
            .HasColumnType("int");

        builder.Property(u => u.Gender)
            .HasConversion<int>()
            .HasColumnType("int");

        // ── Audit / flags ─────────────────────────────────────────────────────
        builder.Property(u => u.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        builder.Property(u => u.IsActive)
            .HasDefaultValue(true);

        builder.Property(u => u.IsEmailVerified)
            .HasDefaultValue(false);

        builder.Property(u => u.IsDeleted)
            .HasDefaultValue(false);

        // ── Indexes ───────────────────────────────────────────────────────────

        // Unique email — filtered so NULL values don't violate uniqueness
        // (patients without email have NULL, not empty string).
        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasFilter("[Email] IS NOT NULL")
            .HasDatabaseName("IX_Users_Email");

        // Unique phone — patients who register by phone use it as primary identifier.
        // Filtered so optional-phone doctors/admins don't collide on NULL.
        builder.HasIndex(u => u.PhoneNumber)
            .IsUnique()
            .HasFilter("[PhoneNumber] IS NOT NULL")
            .HasDatabaseName("IX_Users_PhoneNumber");

        // Soft-delete filter index — dramatically speeds up active-user queries
        builder.HasIndex(u => u.IsDeleted)
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_Users_IsDeleted");

        // ── Table name ────────────────────────────────────────────────────────
        builder.ToTable("Users");
    }
}
