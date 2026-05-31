using DoctorConnect.API.Extensions;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

// ── Swagger custom CSS ────────────────────────────────────────────────────────
// Inline to avoid a static files dependency; only served in Development.
const string SwaggerCustomCss = """
    /* DoctorConnect — Swagger UI branding */
    .topbar { background-color: #0d6efd; }
    .topbar-wrapper img { content: url('/favicon.ico'); width: 32px; height: 32px; }
    .topbar .download-url-wrapper { display: none; }
    .info .title { color: #0d6efd; }
    .scheme-container { background: #f8f9fa; border-radius: 4px; padding: 8px 16px; }
    /* Highlight required fields */
    .required > label::after { content: ' *'; color: #dc3545; font-weight: bold; }
    /* Tag group headers */
    .opblock-tag { font-size: 1.1rem !important; font-weight: 600 !important; }
    """;

// ── Bootstrap logger (before DI is built) ────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting DoctorConnect API");

    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog ───────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .WriteTo.Console(outputTemplate:
                "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} " +
                "{Properties:j}{NewLine}{Exception}")
            .WriteTo.File(
                path: "logs/doctorconnect-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate:
                    "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] " +
                    "{Message:lj} {Properties:j}{NewLine}{Exception}");

        // Azure Application Insights: add Serilog.Sinks.ApplicationInsights package to enable.
        // if (context.HostingEnvironment.IsProduction())
        //     configuration.WriteTo.ApplicationInsights(
        //         context.Configuration["ApplicationInsights:ConnectionString"], TelemetryConverter.Traces);
    });

    // ── Controllers ───────────────────────────────────────────────────────────
    builder.Services.AddControllers(options =>
    {
        options.SuppressAsyncSuffixInActionNames = false;
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
        options.JsonSerializerOptions.DefaultIgnoreCondition =
            System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

    // ── Infrastructure ────────────────────────────────────────────────────────
    builder.Services
        .AddDatabase(builder.Configuration)
        .AddRedisCache(builder.Configuration)
        .AddApplicationServices(builder.Configuration)
        .AddStorageService(builder.Configuration)
        .AddJwtAuthentication(builder.Configuration)
        .AddCorsPolicy(builder.Configuration)
        .AddRateLimiting(builder.Configuration)
        .AddSwaggerDocumentation()
        .AddMiddlewareOptions(builder.Configuration);

    // ── Health checks ──────────────────────────────────────────────────────────
    builder.Services
        .AddHealthChecks()
        .AddDbContextCheck<ApplicationDbContext>("sql-server")
        .AddRedis(
            builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379",
            name: "redis",
            failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded);

    // ── Response compression ──────────────────────────────────────────────────
    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
    });

    // ── Output cache (ASP.NET 8 built-in) ─────────────────────────────────────
    builder.Services.AddOutputCache(options =>
    {
        options.AddBasePolicy(policy => policy.Expire(TimeSpan.FromSeconds(10)));
    });

    // ── SignalR ────────────────────────────────────────────────────────────────
    builder.Services.AddSignalR();

    // ── Background services ────────────────────────────────────────────────────
    builder.Services.AddHostedService<DoctorConnect.API.BackgroundServices.NoShowDetectionService>();
    builder.Services.AddHostedService<DoctorConnect.API.BackgroundServices.AppointmentReminderService>();
    builder.Services.AddHostedService<DoctorConnect.API.BackgroundServices.FailedNotificationRetryService>();

    // ── HTTP Context accessor (for audit fields) ───────────────────────────────
    builder.Services.AddHttpContextAccessor();

    // ── Problem Details (RFC 7807) ─────────────────────────────────────────────
    builder.Services.AddProblemDetails();

    var app = builder.Build();

    // ── Auto-migrate on startup (dev only; use CI pipeline in prod) ───────────
    if (app.Environment.IsDevelopment())
    {
        using var scope = app.Services.CreateScope();
        var db            = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<DoctorConnect.Application.Interfaces.IPasswordHasher>();
        var seederLogger  = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
                                 .CreateLogger("DbSeeder");

        // Apply any pending migrations without dropping the database.
        // Data is preserved between restarts.
        await db.Database.MigrateAsync();

        // Seed essential data (admin user, etc.)
        await DoctorConnect.Infrastructure.Data.DbSeeder.SeedAsync(
            db, passwordHasher, seederLogger);
    }

    // ── Middleware pipeline (order is significant!) ───────────────────────────
    //
    //  1. ResponseCompression   — wrap everything so even error bodies are compressed
    //  2. CorrelationId         — must be first so all downstream logs carry the ID
    //  3. Swagger (dev only)    — before exception handling so Swagger errors surface
    //  4. SecurityHeaders       — added to ALL responses including errors and 503s
    //  5. MaintenanceMode       — block early, before expensive auth/rate-limit work
    //  6. ExceptionHandling     — catch everything below this point
    //  7. RequestLogging        — log after exception handler resolves the status code
    //  8. HttpsRedirection
    //  9. CORS                  — must precede Authentication (preflight requests are anonymous)
    // 10. RateLimiter
    // 11. OutputCache
    // 12. Authentication / Authorization
    // 13. MapControllers

    app.UseResponseCompression();
    app.UseCorrelationId();

    // Swagger is available in Development only.
    // In Production, use Azure API Management or a private docs portal.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger(options =>
        {
            // Serialise enums as strings (matches JsonStringEnumConverter in controllers)
            options.SerializeAsV2 = false;
        });

        app.UseSwaggerUI(ui =>
        {
            ui.SwaggerEndpoint("/swagger/v1/swagger.json", "DoctorConnect API v1");

            // Serve Swagger at the root ("/") — no need to navigate to /swagger
            ui.RoutePrefix = string.Empty;

            // ── UX settings ───────────────────────────────────────────────────
            ui.DocumentTitle = "DoctorConnect API — Swagger UI";
            ui.DisplayRequestDuration();       // shows ms on every request
            ui.EnableDeepLinking();            // shareable URLs per-operation
            ui.EnableFilter();                 // search box above endpoint list
            ui.EnableTryItOutByDefault();      // "Try it out" open by default
            ui.DefaultModelRendering(Swashbuckle.AspNetCore.SwaggerUI.ModelRendering.Example);
            ui.DefaultModelsExpandDepth(-1);   // collapse the schema section by default
            ui.DefaultModelExpandDepth(3);

            // Collapse all operations by default; expand only on click
            ui.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);

            // ── Persistent authorization ──────────────────────────────────────
            // Token survives page refresh (stored in sessionStorage, not localStorage
            // which would be an XSS risk on shared machines).
            ui.ConfigObject.AdditionalItems["persistAuthorization"] = true;
            ui.ConfigObject.AdditionalItems["tagsSorter"] = "alpha";
            ui.ConfigObject.AdditionalItems["operationsSorter"] = "alpha";

            // ── Custom CSS — minor branding ───────────────────────────────────
            ui.InjectStylesheet("/swagger-ui/custom.css");
        });

        // Serve the custom CSS file for Swagger branding
        app.MapGet("/swagger-ui/custom.css", () =>
            Results.Content(SwaggerCustomCss, "text/css"))
            .ExcludeFromDescription();
    }

    app.UseSecurityHeaders();
    app.UseMaintenanceMode();
    app.UseExceptionHandling();
    app.UseRequestLogging();

    app.UseHttpsRedirection();

    // ── Static files (uploaded images) ────────────────────────────────────────
    // Serve /uploads/** from {WebRoot}/uploads without directory listing.
    // Must come BEFORE CORS so preflight requests reach it.
    var uploadsPhysicalPath = Path.Combine(
        app.Environment.WebRootPath
            ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"),
        "uploads");

    // PhysicalFileProvider throws DirectoryNotFoundException when the path does not exist.
    // Create it eagerly so both first-run and clean-clone scenarios work.
    Directory.CreateDirectory(uploadsPhysicalPath);

    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPhysicalPath),
        RequestPath  = "/uploads",
        OnPrepareResponse = ctx =>
        {
            // Cache images for 7 days (GUID names = automatic cache-busting on change)
            ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=604800,immutable";
        },
    });

    app.UseCors("DoctorConnectPolicy");

    if (!builder.Configuration.GetValue<bool>("Testing:DisableRateLimiting"))
        app.UseRateLimiter();
    app.UseOutputCache();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHub<DoctorConnect.API.Hubs.NotificationHub>("/hubs/notifications");

    app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json";
            var result = System.Text.Json.JsonSerializer.Serialize(new
            {
                status = report.Status.ToString(),
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description
                })
            });
            await context.Response.WriteAsync(result);
        }
    });

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "DoctorConnect API terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
