using Xunit;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.InMemory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DoctorConnect.IntegrationTests.Fixtures;

/// <summary>
/// Custom <see cref="WebApplicationFactory{TProgram}"/> that:
/// <list type="bullet">
///   <item>Reads connection strings from environment variables (set by Azure DevOps service containers).</item>
///   <item>Falls back to SQL Server InMemory when environment variables are absent (local dev without Docker).</item>
///   <item>Runs EF Core migrations against the test database on startup.</item>
///   <item>Seeds minimal reference data (one speciality, one doctor, one patient).</item>
/// </list>
/// </summary>
public class DoctorConnectWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Seed IDs — deterministic so integration tests can reference them without lookup
    public static readonly Guid SpecialtyId  = Guid.Parse("00000000-0000-0000-0000-000000000001");
    public static readonly Guid DoctorUserId = Guid.Parse("00000000-0000-0000-0000-000000000010");
    public static readonly Guid DoctorId     = Guid.Parse("00000000-0000-0000-0000-000000000011");
    public static readonly Guid PatientUserId = Guid.Parse("00000000-0000-0000-0000-000000000020");
    public static readonly Guid PatientId    = Guid.Parse("00000000-0000-0000-0000-000000000021");

    private static readonly bool _useRealSqlServer =
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((ctx, config) =>
        {
            // Inject testing values directly so they are available at service-registration
            // time (AddJwtAuthentication reads SecretKey during builder.Build(), before any
            // file-based appsettings are merged from the test output directory).
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:SecretKey"]           = "integration-test-secret-key-must-be-32chars!!",
                ["JwtSettings:Issuer"]              = "DoctorConnect",
                ["JwtSettings:Audience"]            = "DoctorConnectUsers",
                ["JwtSettings:AccessTokenExpiryMinutes"] = "60",
                ["Testing:DisableRateLimiting"]     = "true",
            });

            // Also try the physical file (works in CI where file may be at content root)
            config.AddJsonFile("appsettings.Testing.json", optional: true);

            // Environment variables override everything (used by CI service containers)
            config.AddEnvironmentVariables();
        });

        // Name is evaluated ONCE here so every scope shares the same in-memory store.
        // If Guid.NewGuid() were inside the lambda it would produce a new database name
        // for every scope, making seed data invisible to request scopes.
        var testDbName = $"DoctorConnectTest_{Guid.NewGuid()}";

        builder.ConfigureServices(services =>
        {
            if (!_useRealSqlServer)
            {
                // Replace SQL Server with InMemory for local unit-like integration tests
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<ApplicationDbContext>();

                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseInMemoryDatabase(testDbName)
                           .EnableSensitiveDataLogging()
                           .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            }

            // Replace Redis with in-memory cache for local runs
            if (!_useRealSqlServer)
            {
                services.AddDistributedMemoryCache();
            }

        });
    }

    // ── IAsyncLifetime ────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (_useRealSqlServer)
        {
            // Apply real migrations against the test SQL Server
            await db.Database.MigrateAsync();
        }
        else
        {
            // InMemory: just ensure the schema is created
            await db.Database.EnsureCreatedAsync();
        }

        await SeedAsync(db);
    }

    public new async Task DisposeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (_useRealSqlServer)
        {
            await db.Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }

    // ── Seed ──────────────────────────────────────────────────────────────────

    private static async Task SeedAsync(ApplicationDbContext db)
    {
        // Idempotent — skip if seed already applied
        if (await db.Users.AnyAsync()) return;

        var doctorUser = new User
        {
            Id           = DoctorUserId,
            Email        = "doctor@test.tn",
            PasswordHash = "hashed",
            FirstName    = "Test",
            LastName     = "Doctor",
            Role         = UserRole.Doctor,
            IsActive     = true,
        };

        var patientUser = new User
        {
            Id           = PatientUserId,
            Email        = "patient@test.tn",
            PasswordHash = "hashed",
            FirstName    = "Test",
            LastName     = "Patient",
            Role         = UserRole.Patient,
            IsActive     = true,
        };

        // NOTE: Specialties are already seeded by EF Core's HasData (SpecialtyConfiguration).
        // SpecialtyId 00000000-0000-0000-0000-000000000001 (GENERAL) is always present after
        // EnsureCreatedAsync — do NOT re-insert it here or you'll get a duplicate key error.

        var doctor = new Doctor
        {
            Id            = DoctorId,
            UserId        = DoctorUserId,
            SpecialtyId   = SpecialtyId,
            LicenseNumber = "TN-TEST-001",
            IsAvailable   = true,
            IsVerified    = true,
            ConsultationDurationMinutes = 30,
            Availabilities = new List<DoctorAvailability>
            {
                new()
                {
                    Id        = Guid.Parse("00000000-0000-0000-0000-000000000031"),
                    DoctorId  = DoctorId,
                    DayOfWeek = DayOfWeek.Monday,
                    StartTime = new TimeOnly(8, 0),
                    EndTime   = new TimeOnly(18, 0),
                    IsActive  = true,
                }
            }
        };

        var patient = new Patient
        {
            Id     = PatientId,
            UserId = PatientUserId,
        };

        db.Users.AddRange(doctorUser, patientUser);
        db.Doctors.Add(doctor);
        db.Patients.Add(patient);

        await db.SaveChangesAsync();
    }

    // ── HTTP client helpers ───────────────────────────────────────────────────

    /// <summary>Creates an <see cref="HttpClient"/> pre-configured with a JWT for the given user.</summary>
    public HttpClient CreateAuthenticatedClient(Guid userId, string role)
    {
        var client = CreateClient();
        var token  = JwtTestHelper.GenerateToken(userId, role, Services);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public HttpClient CreatePatientClient() =>
        CreateAuthenticatedClient(PatientUserId, "Patient");

    public HttpClient CreateDoctorClient() =>
        CreateAuthenticatedClient(DoctorUserId, "Doctor");
}
