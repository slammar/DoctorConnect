using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Infrastructure.Data;

/// <summary>
/// Seeds essential reference data and dev-mode accounts after migrations run.
/// Called once on startup; all operations are idempotent.
/// </summary>
public static class DbSeeder
{
    /// <summary>
    /// Seeds the admin user if no Admin-role user exists yet.
    /// Credentials: admin@doctorconnect.tn / Admin@123456
    /// </summary>
    public static async Task SeedAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        await SeedAdminAsync(db, passwordHasher, logger, cancellationToken);
        await SeedSystemSettingsAsync(db, logger, cancellationToken);
    }

    // ── Admin user ────────────────────────────────────────────────────────────

    private static async Task SeedAdminAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        const string adminEmail    = "admin@doctorconnect.tn";
        const string adminPassword = "Admin@123456";

        var exists = await db.Set<User>()
            .AnyAsync(u => u.Role == UserRole.Admin, cancellationToken);

        if (exists) return;

        var admin = new User
        {
            Id               = Guid.NewGuid(),
            FirstName        = "Super",
            LastName         = "Admin",
            Email            = adminEmail,
            PasswordHash     = passwordHasher.Hash(adminPassword),
            Role             = UserRole.Admin,
            IsEmailVerified  = true,
            IsActive         = true,
            CreatedAt        = DateTime.UtcNow,
            CreatedBy        = "seed",
        };

        db.Set<User>().Add(admin);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Admin user seeded: {Email} (change the password before going to production!)",
            adminEmail);
    }

    // ── System settings ────────────────────────────────────────────────────────

    private static async Task SeedSystemSettingsAsync(
        ApplicationDbContext db,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var anyExists = await db.SystemSettings.AnyAsync(cancellationToken);
        if (anyExists) return;

        var now = DateTime.UtcNow;

        var settings = new List<SystemSetting>
        {
            // Site
            new() { Key = "site.name",            Value = "DoctorConnect",          Category = "site",          DataType = "string",  Description = "Nom de la plateforme",                     UpdatedAt = now },
            new() { Key = "site.supportEmail",     Value = "support@doctorconnect.tn", Category = "site",        DataType = "string",  Description = "Adresse email du support",                 UpdatedAt = now },
            new() { Key = "site.maintenanceMode",  Value = "false",                  Category = "site",          DataType = "bool",    Description = "Active le mode maintenance",               UpdatedAt = now },

            // Features
            new() { Key = "features.registrationEnabled",  Value = "true",   Category = "features", DataType = "bool", Description = "Permet l'inscription de nouveaux utilisateurs", UpdatedAt = now },
            new() { Key = "features.virtualConsultation",  Value = "true",   Category = "features", DataType = "bool", Description = "Active les consultations virtuelles",             UpdatedAt = now },
            new() { Key = "features.reviewsEnabled",       Value = "true",   Category = "features", DataType = "bool", Description = "Active le système d'avis patients",              UpdatedAt = now },
            new() { Key = "features.smsNotifications",     Value = "false",  Category = "features", DataType = "bool", Description = "Active les notifications SMS (Twilio)",           UpdatedAt = now },
            new() { Key = "features.emailNotifications",   Value = "true",   Category = "features", DataType = "bool", Description = "Active les notifications par email",             UpdatedAt = now },

            // Booking
            new() { Key = "booking.maxDaysInAdvance",      Value = "60",   Category = "booking", DataType = "int",     Description = "Nombre max de jours pour réserver à l'avance",  UpdatedAt = now },
            new() { Key = "booking.cancellationWindowHours", Value = "24", Category = "booking", DataType = "int",     Description = "Délai minimum d'annulation (heures)",           UpdatedAt = now },
            new() { Key = "booking.reminderHoursBefore",   Value = "24",   Category = "booking", DataType = "int",     Description = "Délai d'envoi du rappel avant le RDV (heures)", UpdatedAt = now },

            // Notifications
            new() { Key = "notifications.otpTtlMinutes",   Value = "10",   Category = "notifications", DataType = "int", Description = "Durée de validité de l'OTP (minutes)",         UpdatedAt = now },
            new() { Key = "notifications.otpCooldownSecs", Value = "60",   Category = "notifications", DataType = "int", Description = "Cooldown entre deux OTPs (secondes)",          UpdatedAt = now },
            new() { Key = "notifications.maxOtpAttempts",  Value = "5",    Category = "notifications", DataType = "int", Description = "Tentatives max avant blocage OTP",             UpdatedAt = now },
        };

        db.SystemSettings.AddRange(settings);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {Count} system settings.", settings.Count);
    }
}
