using System.Text;
using DoctorConnect.API.Auth;
using DoctorConnect.API.Hubs;
using DoctorConnect.API.Middleware;
using Microsoft.AspNetCore.RateLimiting;
using DoctorConnect.API.Swagger;
using DoctorConnect.API.Swagger.Examples;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Application.Services;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Admin;
using DoctorConnect.Infrastructure.Audit;
using DoctorConnect.Infrastructure.Auth;
using DoctorConnect.Infrastructure.Caching;
using DoctorConnect.Infrastructure.Data;
using DoctorConnect.Infrastructure.Email;
using DoctorConnect.Infrastructure.Security;
using DoctorConnect.Infrastructure.Settings;
using DoctorConnect.Infrastructure.Sms;
using DoctorConnect.Infrastructure.Storage;
using DoctorConnect.Infrastructure.UnitOfWork;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using StackExchange.Redis;

namespace DoctorConnect.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration config)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(
                config.GetConnectionString("DefaultConnection"),
                sql =>
                {
                    sql.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                    sql.CommandTimeout(60);
                    sql.MigrationsAssembly("DoctorConnect.Infrastructure");
                });

            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTrackingWithIdentityResolution);
        });

        return services;
    }

    public static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        IConfiguration config)
    {
        var redisConnectionString = config.GetConnectionString("Redis");

        if (string.IsNullOrEmpty(redisConnectionString))
        {
            // Fallback to in-memory cache in Development
            services.AddDistributedMemoryCache();
            return services;
        }

        services.AddSingleton<IConnectionMultiplexer>(
            ConnectionMultiplexer.Connect(redisConnectionString));

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
            options.InstanceName = "DoctorConnect:";
        });

        return services;
    }

    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration config)
    {
        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                // Read config inside the lambda: the options factory is invoked lazily on the
                // first authenticated request, at which point all configuration sources
                // (including test overrides injected by WebApplicationFactory) are fully merged.
                var jwtSettings = config.GetSection("JwtSettings");
                var secretKey   = jwtSettings["SecretKey"]
                    ?? throw new InvalidOperationException("JWT SecretKey is not configured.");

                if (string.IsNullOrEmpty(secretKey))
                    throw new InvalidOperationException("JwtSettings:SecretKey must not be empty.");

                options.RequireHttpsMetadata = false; // relaxed in test environments; production enforces via HSTS
                options.SaveToken = false;

                // .NET 8 JwtBearerHandler uses JsonWebTokenHandler by default,
                // which does NOT apply DefaultInboundClaimTypeMap.
                // Disable legacy mapping explicitly and declare the raw JWT claim names.
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwtSettings["Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),

                    // Tell the framework which JWT claim carries the role and the user id.
                    // These must match the claim names written by JwtService (short JWT names,
                    // because JwtSecurityTokenHandler maps ClaimTypes.Role → "role"
                    // and ClaimTypes.NameIdentifier → "nameid" when writing the token).
                    RoleClaimType = "role",   // fixes [Authorize(Roles = "Admin")] → 403
                    NameClaimType = "sub",    // fixes User.Identity.Name
                };

                options.Events = new JwtBearerEvents
                {
                    // Support JWT from SignalR query string (future use)
                    OnMessageReceived = ctx =>
                    {
                        var accessToken = ctx.Request.Query["access_token"];
                        var path        = ctx.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                            ctx.Token = accessToken;
                        return Task.CompletedTask;
                    },

                    // Log token validation failures for security auditing
                    OnAuthenticationFailed = ctx =>
                    {
                        var logger = ctx.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("JwtBearer");

                        if (ctx.Exception is SecurityTokenExpiredException)
                        {
                            // Expected for normal access-token expiry — debug level only
                            logger.LogDebug(
                                "JWT expired for {Path} from {IP}",
                                ctx.HttpContext.Request.Path,
                                ctx.HttpContext.Connection.RemoteIpAddress);
                        }
                        else
                        {
                            // Unexpected: tampered signature, wrong issuer, etc.
                            logger.LogWarning(
                                ctx.Exception,
                                "JWT validation failed for {Path} from {IP}: {Message}",
                                ctx.HttpContext.Request.Path,
                                ctx.HttpContext.Connection.RemoteIpAddress,
                                ctx.Exception.Message);
                        }

                        return Task.CompletedTask;
                    },

                    // Suppress WWW-Authenticate header details in production
                    // to avoid leaking token validation configuration.
                    OnChallenge = ctx =>
                    {
                        ctx.Response.Headers["WWW-Authenticate"] = "Bearer";
                        return Task.CompletedTask;
                    },
                };
            });

        return services;
    }

    public static IServiceCollection AddSwaggerDocumentation(
        this IServiceCollection services)
    {
        // Enable [SwaggerOperation], [SwaggerResponse], [SwaggerSchema] attributes
        services.AddSwaggerGen(options =>
        {
            // ── Document metadata ─────────────────────────────────────────────
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title       = "DoctorConnect API",
                Version     = "v1",
                Description =
                    "REST API for **DoctorConnect** — Tunisia's medical appointment platform.\n\n" +
                    "## Authentication\n" +
                    "Most endpoints require a **JWT Bearer token**. " +
                    "Click **Authorize** (🔒) and enter: `Bearer <your_token>`\n\n" +
                    "## Pagination\n" +
                    "Paginated endpoints return `X-Total-Count` and `X-Total-Pages` response headers.\n\n" +
                    "## Error Format\n" +
                    "All errors return `{ success, code, message, traceId }` — use `traceId` when reporting issues.",
                Contact = new OpenApiContact
                {
                    Name  = "DoctorConnect API Support",
                    Email = "api@doctorconnect.tn",
                    Url   = new Uri("https://docs.doctorconnect.tn")
                },
                License = new OpenApiLicense
                {
                    Name = "Proprietary",
                    Url  = new Uri("https://doctorconnect.tn/terms")
                }
            });

            // ── JWT Bearer security scheme ─────────────────────────────────────
            // SecuritySchemeType.Http is the correct type for Bearer tokens.
            // (ApiKey type is for header/query-param API keys — common mistake.)
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type        = SecuritySchemeType.Http,
                Scheme      = "bearer",
                BearerFormat = "JWT",
                In          = ParameterLocation.Header,
                Name        = "Authorization",
                Description =
                    "Enter your JWT access token.\n\n" +
                    "**How to get a token:** `POST /api/v1/auth/login`\n\n" +
                    "The token is automatically prefixed with `Bearer ` — paste only the token value."
            });

            // ── Filters ───────────────────────────────────────────────────────

            // Adds 🔒 padlock and role requirements per-operation (not globally)
            options.OperationFilter<AuthorizeCheckOperationFilter>();

            // Injects 401 / 429 / 500 responses on every operation
            options.OperationFilter<DefaultResponseFilter>();

            // Documents X-Total-Count / X-Total-Pages headers on paged operations
            options.OperationFilter<PaginationHeadersFilter>();

            // Injects concrete request/response examples
            options.OperationFilter<AppointmentExamplesFilter>();
            options.OperationFilter<AuthExamplesFilter>();

            // Renders enums as "0 = Pending | 1 = Confirmed | …" in the schema
            options.SchemaFilter<EnumSchemaFilter>();

            // ── Tag descriptions ──────────────────────────────────────────────
            options.TagActionsBy(api =>
            {
                // Use the [Tags] attribute if present; fall back to controller name
                if (api.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor desc)
                {
                    var tagAttr = desc.MethodInfo.GetCustomAttributes(true)
                        .OfType<Microsoft.AspNetCore.Http.TagsAttribute>()
                        .FirstOrDefault()
                        ?? desc.ControllerTypeInfo.GetCustomAttributes(true)
                            .OfType<Microsoft.AspNetCore.Http.TagsAttribute>()
                            .FirstOrDefault();

                    if (tagAttr?.Tags?.Count > 0)
                        return tagAttr.Tags.ToList();

                    return [desc.ControllerName];
                }
                return [api.GroupName ?? "General"];
            });

            options.DocInclusionPredicate((_, _) => true);

            // Render tag groups in a fixed order
            options.OrderActionsBy(api => $"{api.GroupName}_{api.HttpMethod}_{api.RelativePath}");

            // ── XML documentation ─────────────────────────────────────────────
            // GenerateDocumentationFile = true in .csproj ensures the XML is produced.
            // Load both the API project XML and the Application project XML (for DTOs).
            var baseDir = AppContext.BaseDirectory;

            foreach (var xmlFile in new[]
            {
                "DoctorConnect.API.xml",
                "DoctorConnect.Application.xml"
            })
            {
                var xmlPath = Path.Combine(baseDir, xmlFile);
                if (File.Exists(xmlPath))
                    options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }

            // ── Misc ──────────────────────────────────────────────────────────

            // Builds unique, human-readable schema IDs that survive same-named DTOs
            // in different namespaces AND nested generics of arbitrary depth.
            //
            // Non-generic:  Appointments.DoctorSummaryDto → Appointments_DoctorSummaryDto
            //               Doctors.DoctorSummaryDto      → Doctors_DoctorSummaryDto
            // Generic (recursive):
            //   ApiResponse<PagedResultDto<Doctors.DoctorSummaryDto>>
            //     → ApiResponse_PagedResultDto_Doctors_DoctorSummaryDto
            //   ApiResponse<PagedResultDto<Appointments.AppointmentSummaryDto>>
            //     → ApiResponse_PagedResultDto_Appointments_AppointmentSummaryDto
            options.CustomSchemaIds(type =>
            {
                static string Build(Type t)
                {
                    if (!t.IsGenericType)
                    {
                        // Qualify with immediate parent namespace segment to avoid collisions
                        var parts = t.FullName?.Split('.');
                        return parts?.Length >= 2 ? $"{parts[^2]}_{parts[^1]}" : t.Name;
                    }

                    var baseName = t.Name.Split('`')[0];
                    var args     = string.Join("_", t.GetGenericArguments().Select(Build));
                    return $"{baseName}_{args}";
                }

                return Build(type);
            });

            options.EnableAnnotations();
        });

        return services;
    }

    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration config)
    {
        // Infrastructure
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICacheService, CacheService>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<IDataProtectionService, DataProtectionService>();

        // JWT (singleton: stateless, thread-safe)
        services.Configure<JwtSettings>(config.GetSection(JwtSettings.SectionName));
        services.AddSingleton<IJwtService, JwtService>();

        // Twilio SMS (SDK manages its own HTTP — no typed HttpClient needed)
        services.Configure<TwilioOptions>(config.GetSection(TwilioOptions.SectionName));
        services.AddScoped<ISmsService, TwilioSmsService>();

        // SendGrid email (typed HttpClient)
        services.Configure<SendGridOptions>(config.GetSection(SendGridOptions.SectionName));
        services.AddHttpClient<IEmailService, SendGridEmailService>();

        // Notification infrastructure
        services.AddScoped<INotificationTemplateService, NotificationTemplateService>();
        services.AddScoped<ISignalRNotifier, HubContextSignalRNotifier>();

        // Application services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ISpecialtyService, SpecialtyService>();
        services.AddScoped<IUploadService, UploadService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IPatientService, PatientService>();

        // Phase 9 — Admin / Audit / Settings
        services.AddHttpContextAccessor();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<ISystemSettingsService, SystemSettingsService>();
        services.AddScoped<IAdminStatsService, AdminStatsService>();
        services.AddScoped<IAdminUsersService, AdminUsersService>();
        services.AddScoped<IAuditLogQueryService, AuditLogQueryService>();

        return services;
    }
    
    /// <summary>
    /// Registers local file-system storage.
    /// The <see cref="StorageOptions.PhysicalBasePath"/> is resolved to an absolute path
    /// under <c>WebRootPath</c> at startup so the service never receives a relative path.
    /// </summary>
    public static IServiceCollection AddStorageService(
        this IServiceCollection services,
        IConfiguration config)
    {
        // Bind from appsettings "Storage" section, then fix up the physical path
        services.AddOptions<StorageOptions>()
            .Bind(config.GetSection(StorageOptions.SectionName))
            .PostConfigure<IWebHostEnvironment>((opts, env) =>
            {
                // Resolve relative BasePath against the web root
                var webRoot = env.WebRootPath
                    ?? Path.Combine(env.ContentRootPath, "wwwroot");

                if (!Path.IsPathRooted(opts.PhysicalBasePath))
                    opts.PhysicalBasePath = Path.Combine(webRoot, opts.PhysicalBasePath);

                // Ensure the directory exists at startup
                Directory.CreateDirectory(opts.PhysicalBasePath);
            });

        services.AddScoped<IStorageService, LocalStorageService>();

        return services;
    }

    public static IServiceCollection AddCorsPolicy(
        this IServiceCollection services,
        IConfiguration config)
    {
        var corsSection    = config.GetSection("Cors");
        var allowedOrigins = corsSection.GetSection("AllowedOrigins").Get<string[]>() ?? [];

        // AllowCredentials() is needed for cookie-based refresh tokens in the Angular client.
        // IMPORTANT: AllowCredentials() cannot be combined with AllowAnyOrigin() —
        // a wildcard origin would allow any site to make credentialed requests.
        var allowCredentials = corsSection.GetValue("AllowCredentials", false);

        services.AddCors(options =>
        {
            options.AddPolicy("DoctorConnectPolicy", policy =>
            {
                if (allowedOrigins.Length > 0)
                {
                    policy.WithOrigins(allowedOrigins);
                    // AllowCredentials is required for SignalR WebSocket connections
                    if (allowCredentials)
                        policy.AllowCredentials();
                }
                else
                {
                    // Development fallback: specific origins with credentials for SignalR
                    policy.WithOrigins("http://localhost:4200", "https://localhost:4200")
                          .AllowCredentials();
                }

                policy
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders(
                        CorrelationIdMiddleware.HeaderName,  // X-Correlation-ID
                        "X-Total-Count",
                        "X-Total-Pages")
                    // Cache preflight responses for 1 hour to reduce OPTIONS round-trips
                    .SetPreflightMaxAge(TimeSpan.FromHours(1));
            });
        });

        return services;
    }

    /// <summary>
    /// Registers configuration-bound option classes for custom middleware
    /// (<see cref="SecurityHeadersMiddleware"/>, <see cref="MaintenanceModeMiddleware"/>).
    /// Uses IOptionsMonitor internally so changes to appsettings
    /// take effect at runtime without restarting the process.
    /// </summary>
    public static IServiceCollection AddMiddlewareOptions(
        this IServiceCollection services,
        IConfiguration config)
    {
        services.Configure<SecurityHeadersOptions>(config.GetSection("SecurityHeaders"));
        services.Configure<MaintenanceModeOptions>(config.GetSection("MaintenanceMode"));
        return services;
    }

    public static IServiceCollection AddRateLimiting(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        services.AddRateLimiter(options =>
        {
            // Global sliding window: 100 req / 10s per IP
            options.AddSlidingWindowLimiter("GlobalPolicy", o =>
            {
                o.PermitLimit = 100;
                o.Window = TimeSpan.FromSeconds(10);
                o.SegmentsPerWindow = 5;
                o.QueueProcessingOrder = System.Threading.RateLimiting.QueueProcessingOrder.OldestFirst;
                o.QueueLimit = 10;
            });

            // Strict policy for auth endpoints
            options.AddFixedWindowLimiter("AuthPolicy", o =>
            {
                o.PermitLimit = 5;
                o.Window = TimeSpan.FromMinutes(1);
                o.QueueLimit = 0;
            });

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        });

        return services;
    }
}
