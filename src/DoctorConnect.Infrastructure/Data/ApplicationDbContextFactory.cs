using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DoctorConnect.Infrastructure.Data;

/// <summary>
/// Used by EF Core CLI tools (dotnet ef migrations add / database update)
/// when the DI container is not available (design time).
///
/// Usage from solution root:
///   dotnet ef migrations add InitialCreate \
///     --project src/DoctorConnect.Infrastructure \
///     --startup-project src/DoctorConnect.API \
///     --output-dir Data/Migrations
///
///   dotnet ef database update \
///     --project src/DoctorConnect.Infrastructure \
///     --startup-project src/DoctorConnect.API
/// </summary>
public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        // Walk up from Infrastructure bin to solution root, then find appsettings
        var basePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "..", "DoctorConnect.API");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' not found in appsettings. " +
                "Ensure appsettings.Development.json is present next to the API project.");

        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseSqlServer(
            connectionString,
            sql =>
            {
                sql.MigrationsAssembly("DoctorConnect.Infrastructure");
                sql.EnableRetryOnFailure(maxRetryCount: 3);
                sql.CommandTimeout(120); // longer timeout for migration scripts
            });

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
