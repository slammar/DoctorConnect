# DoctorConnect — Backend Deep Dive

> **Stack** : ASP.NET Core 8 · C# · Entity Framework Core 8 · SQL Server 2022 · Redis  
> **Dernière mise à jour** : 2026-05-09

---

## Table des matières

1. [Vue d'ensemble de l'architecture](#1-vue-densemble-de-larchitecture)
2. [Démarrage de l'application (Program.cs)](#2-démarrage-de-lapplication-programcs)
3. [Pipeline Middleware](#3-pipeline-middleware)
4. [Authentification JWT](#4-authentification-jwt)
5. [Controllers — Les endpoints](#5-controllers--les-endpoints)
6. [Services Application — La logique métier](#6-services-application--la-logique-métier)
7. [Repositories et Unit of Work](#7-repositories-et-unit-of-work)
8. [Entity Framework Core et la base de données](#8-entity-framework-core-et-la-base-de-données)
9. [Caching (Redis)](#9-caching-redis)
10. [Chiffrement des données sensibles](#10-chiffrement-des-données-sensibles)
11. [Système de notifications multi-canal](#11-système-de-notifications-multi-canal)
12. [Services de fond (Background Services)](#12-services-de-fond-background-services)
13. [Audit et traçabilité](#13-audit-et-traçabilité)
14. [Gestion des erreurs](#14-gestion-des-erreurs)
15. [Flux de données complets (bout en bout)](#15-flux-de-données-complets-bout-en-bout)

---

## 1. Vue d'ensemble de l'architecture

### Clean Architecture — Le principe fondamental

```
┌──────────────────────────────────────────────────────────────┐
│  DoctorConnect.API  (Controllers, Middleware, Hubs, JWT)     │
│  ↓ appelle                                                   │
│  DoctorConnect.Application  (Services, DTOs, Interfaces)     │
│  ↓ appelle                                                   │
│  DoctorConnect.Domain  (Entités, Enums, Exceptions)          │
│  ↑ implémenté par                                            │
│  DoctorConnect.Infrastructure  (EF Core, Repos, SMS, Email)  │
└──────────────────────────────────────────────────────────────┘
```

**Règle d'or** : les dépendances ne pointent QUE vers l'intérieur. Le Domain ne connaît rien des autres couches.

### Pourquoi cette architecture ?

- **Testabilité** : les services peuvent être testés avec des mocks (sans base de données réelle)
- **Flexibilité** : remplacer SQL Server par PostgreSQL ? Seule l'Infrastructure change
- **Clarté** : chaque couche a une responsabilité unique et bien définie

### Cycle de vie d'une requête HTTP

```
Client HTTP
    ↓
Middleware Pipeline (corrélation, sécurité, exceptions, logging...)
    ↓
Controller (valide les inputs, extrait l'identité de l'utilisateur)
    ↓
Service Application (logique métier, validations de règles)
    ↓
Repository via IUnitOfWork (accès aux données)
    ↓
Entity Framework Core
    ↓
SQL Server
    ↑
(Remonte dans l'ordre inverse)
    ↑
Response JSON → Client
```

---

## 2. Démarrage de l'application (Program.cs)

**Fichier** : `DoctorConnect.API/Program.cs`

### Enregistrement des services (DI Container)

```csharp
// Base de données SQL Server avec retry automatique
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(
        maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(30)
    )));

// Cache Redis (avec fallback mémoire en développement)
builder.Services.AddStackExchangeRedisCache(options =>
    options.Configuration = builder.Configuration["ConnectionStrings:Redis"]);

// JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => {
        options.TokenValidationParameters = new TokenValidationParameters {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ValidateIssuer = true, ValidIssuer = issuer,
            ValidateAudience = true, ValidAudience = audience,
            RoleClaimType = "role"  // IMPORTANT : claim court, pas ClaimTypes.Role
        };
    });

// Rate Limiting
builder.Services.AddRateLimiter(options => {
    options.AddPolicy("GlobalPolicy", context =>
        RateLimitPartition.GetSlidingWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString(),
            _ => new SlidingWindowRateLimiterOptions {
                PermitLimit = 100, Window = TimeSpan.FromSeconds(10)
            }));
    options.AddPolicy("AuthPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString(),
            _ => new FixedWindowRateLimiterOptions {
                PermitLimit = 5, Window = TimeSpan.FromMinutes(1)
            }));
});

// SignalR (notifications temps réel)
builder.Services.AddSignalR();

// Services métier (voir ServiceCollectionExtensions.cs)
builder.Services.AddApplicationServices(builder.Configuration);
```

### Auto-migration en développement

```csharp
// En Development uniquement : recrée la base à chaque démarrage
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    
    // Force la fermeture des connexions SSMS ouvertes
    await db.Database.ExecuteSqlRawAsync(
        "ALTER DATABASE [DoctorConnectDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE");
    
    await db.Database.EnsureDeletedAsync();   // Supprime la base
    await db.Database.MigrateAsync();          // Recrée depuis les migrations
    
    // Insère les données initiales (admin + spécialités + paramètres système)
    await DbSeeder.SeedAsync(db, ...);
}
```

### Enregistrement des routes

```csharp
app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications"); // WebSocket SignalR
app.MapHealthChecks("/health");
```

---

## 3. Pipeline Middleware

L'ordre est **critique** — chaque middleware enveloppe les suivants.

```
Requête entrante
    ↓ ResponseCompression — compresse la réponse (gzip)
    ↓ CorrelationIdMiddleware — injecte X-Correlation-ID
    ↓ [Swagger — dev only]
    ↓ SecurityHeadersMiddleware — ajoute les en-têtes de sécurité
    ↓ MaintenanceModeMiddleware — 503 si maintenance activée
    ↓ ExceptionMiddleware — attrape toutes les exceptions
    ↓ RequestLoggingMiddleware — log la requête
    ↓ HttpsRedirection
    ↓ StaticFiles — sert /uploads/**
    ↓ CORS
    ↓ RateLimiter — limite les requêtes par IP
    ↓ OutputCache — cache HTTP 10s
    ↓ Authentication — valide le JWT
    ↓ Authorization — vérifie les rôles
    ↓ Controllers / SignalR Hub / HealthChecks
    ↑ (remonte dans l'ordre inverse)
Réponse sortante
```

### CorrelationIdMiddleware

**Fichier** : `DoctorConnect.API/Middleware/CorrelationIdMiddleware.cs`

```csharp
public async Task InvokeAsync(HttpContext context)
{
    // Récupère l'ID du client ou en génère un nouveau
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault()
                       ?? Guid.NewGuid().ToString("N")[..16];
    
    // Renvoie l'ID dans la réponse pour que le client puisse tracer
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    
    // Injecte dans Serilog → tous les logs de cette requête portent l'ID
    using (LogContext.PushProperty("CorrelationId", correlationId))
    {
        // Stocke pour les services (AuditService l'utilise)
        context.Items["CorrelationId"] = correlationId;
        await _next(context);
    }
}
```

### ExceptionMiddleware

**Fichier** : `DoctorConnect.API/Middleware/ExceptionMiddleware.cs`

```csharp
public async Task InvokeAsync(HttpContext context)
{
    try
    {
        await _next(context); // Tente d'exécuter la suite
    }
    catch (Exception exception)
    {
        // Mappe l'exception vers un code HTTP + message approprié
        var (statusCode, response) = MapException(exception);
        
        // Log avec contexte complet
        _logger.LogError(exception,
            "Unhandled exception: {Type} | User: {UserId} | CorrelationId: {CorrelationId}",
            exception.GetType().Name, GetUserId(context), GetCorrelationId(context));
        
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(response);
    }
}

private (int statusCode, ApiErrorResponse response) MapException(Exception ex) => ex switch
{
    NotFoundException        e => (404, BuildError(e.Code, e.Message)),
    ConflictException        e => (409, BuildError(e.Code, e.Message)),
    BusinessRuleException    e => (422, BuildError(e.Code, e.Message)),
    UnauthorizedException    e => (401, BuildError(e.Code, e.Message)),
    ForbiddenException       e => (403, BuildError(e.Code, e.Message)),
    ValidationException      e => (400, BuildError(e.Code, e.Message, e.Errors)),
    DbUpdateConcurrencyException _ => (409, BuildError("CONCURRENCY_CONFLICT",
                                      "Ce créneau vient d'être réservé par un autre patient.")),
    OperationCanceledException _ => (408, BuildError("REQUEST_CANCELLED", "Requête annulée.")),
    _ => (500, BuildError("INTERNAL_ERROR",
          isDev ? ex.Message : "Une erreur inattendue s'est produite."))
};
```

### SecurityHeadersMiddleware

**Fichier** : `DoctorConnect.API/Middleware/SecurityHeadersMiddleware.cs`

```csharp
context.Response.Headers["X-Content-Type-Options"] = "nosniff";
context.Response.Headers["X-Frame-Options"] = "DENY";
context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
context.Response.Headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; ...";

// Supprime les en-têtes qui révèlent la technologie utilisée
context.Response.Headers.Remove("Server");
context.Response.Headers.Remove("X-Powered-By");
```

### MaintenanceModeMiddleware

```csharp
// Hot-reloadable via IOptionsMonitor (pas besoin de redémarrer l'API)
private readonly IOptionsMonitor<MaintenanceModeOptions> _options;

public async Task InvokeAsync(HttpContext context)
{
    var opts = _options.CurrentValue; // Lit la config à chaque requête
    
    if (!opts.IsEnabled) { await _next(context); return; }
    
    // Bypass pour : health check, Swagger, IPs admin configurées
    if (IsBypassed(context, opts)) { await _next(context); return; }
    
    context.Response.StatusCode = 503;
    context.Response.Headers["Retry-After"] = opts.EstimatedEndUtc?.ToString("R");
    await context.Response.WriteAsJsonAsync(new {
        success = false,
        message = opts.Message ?? "Service temporairement indisponible."
    });
}
```

### RequestLoggingMiddleware

```csharp
// Log structuré par requête (sans les corps — protection PII)
_logger.Log(
    logLevel,  // Error (5xx), Warning (4xx ou >2s), Info (autres)
    "HTTP {Method} {Path} {StatusCode} in {ElapsedMs}ms | IP: {Ip} | {UserAgent}",
    method, path, statusCode, elapsedMs, clientIp, userAgent[..200]
);
```

---

## 4. Authentification JWT

**Fichier** : `DoctorConnect.API/Auth/JwtService.cs`

### Génération du token d'accès

```csharp
public string GenerateAccessToken(User user)
{
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(JwtRegisteredClaimNames.Email, user.Email ?? ""),
        new Claim(JwtRegisteredClaimNames.GivenName, user.FirstName),
        new Claim(JwtRegisteredClaimNames.FamilyName, user.LastName),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim("role", user.Role.ToString()),           // "Doctor", "Patient"...
        new Claim("is_active", user.IsActive.ToString()),
        new Claim("is_email_verified", user.IsEmailVerified.ToString()),
    };
    
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    
    var token = new JwtSecurityToken(
        issuer: _settings.Issuer,
        audience: _settings.Audience,
        claims: claims,
        expires: DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpiryMinutes), // 15 min
        signingCredentials: creds
    );
    
    return new JwtSecurityTokenHandler().WriteToken(token);
}
```

### Génération du refresh token

```csharp
public string GenerateRefreshToken()
{
    // 64 octets aléatoires = 512 bits = pratiquement impossible à deviner
    var randomBytes = new byte[64];
    using var rng = RandomNumberGenerator.Create();
    rng.GetBytes(randomBytes);
    return Convert.ToBase64String(randomBytes);
}
```

### Structure d'un JWT décodé

```json
{
  "sub": "550e8400-e29b-41d4-a716-446655440000",
  "email": "patient@example.com",
  "given_name": "Ahmed",
  "family_name": "Ben Ali",
  "jti": "unique-token-id",
  "role": "Patient",
  "is_active": "true",
  "is_email_verified": "true",
  "iat": 1746786000,
  "exp": 1746786900
}
```

**Note importante** : Le claim `role` utilise la **clé courte** `"role"`, pas `System.Security.Claims.ClaimTypes.Role`. La configuration JWT doit correspondre :

```csharp
// ServiceCollectionExtensions.cs
options.TokenValidationParameters = new TokenValidationParameters {
    RoleClaimType = "role"  // Sans ça, [Authorize(Roles="Doctor")] ne fonctionnerait pas
};
```

### Validation du token à chaque requête

ASP.NET Core valide automatiquement le JWT sur chaque requête protégée :
1. Lit l'en-tête `Authorization: Bearer <token>`
2. Vérifie la signature avec la clé secrète (HS256)
3. Vérifie que l'émetteur et l'audience correspondent
4. Vérifie que le token n'est pas expiré
5. Peuple `HttpContext.User` avec les claims

---

## 5. Controllers — Les endpoints

### Pattern commun à tous les controllers

```csharp
[ApiController]
[Route("api/v1/[controller]")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _service;
    private readonly ILogger<AppointmentsController> _logger;
    
    // Utilitaire : extrait le userId depuis le JWT (claim "sub")
    private Guid CurrentUserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    
    // Format de réponse universel
    private Ok<ApiResponse<T>> Success<T>(T data, string message = "Success") =>
        Ok(new ApiResponse<T> { Success = true, Data = data, Message = message, 
                                TraceId = HttpContext.TraceIdentifier });
}
```

---

### AuthController

**Fichier** : `DoctorConnect.API/Controllers/AuthController.cs`

#### POST /auth/login

```csharp
[HttpPost("login")]
[EnableRateLimiting("AuthPolicy")]  // 5 requêtes/minute max
public async Task<IActionResult> Login([FromBody] LoginRequest request)
{
    var result = await _authService.LoginAsync(request);
    return Success(result, "Connexion réussie.");
}
```

**Ce que fait `LoginAsync`** (dans AuthService) :
1. Cherche l'utilisateur par email OU téléphone
2. Vérifie que le compte est actif
3. Compare le mot de passe avec `BcryptPasswordHasher.VerifyPassword()`
4. Génère access token (15 min) + refresh token (7 jours)
5. Sauvegarde le refresh token en base + `RefreshTokenIssuedAt`
6. Retourne `AuthResponse { accessToken, refreshToken, expiresAt, user }`

#### POST /auth/refresh-token

```csharp
[HttpPost("refresh-token")]
public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
{
    var result = await _authService.RefreshTokenAsync(request.RefreshToken);
    return Success(result);
}
```

**Ce que fait `RefreshTokenAsync`** :
1. Cherche l'utilisateur avec ce refresh token exact en base
2. Vérifie que `RefreshTokenExpiryTime > maintenant` (7 jours)
3. Vérifie que `RefreshTokenIssuedAt + 30 jours > maintenant` (plafond absolu de session)
4. Génère une **nouvelle paire** de tokens (rotation)
5. Revoque l'ancien refresh token (remplacé en base)
6. Retourne la nouvelle paire

#### POST /auth/forgot-password

```csharp
[HttpPost("forgot-password")]
[EnableRateLimiting("AuthPolicy")]
public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
{
    await _authService.ForgotPasswordAsync(request.PhoneNumber);
    // Toujours 200 — ne révèle pas si le téléphone existe
    return Success<object>(null!, "Si ce numéro est enregistré, un OTP a été envoyé.");
}
```

---

### AppointmentsController

**Fichier** : `DoctorConnect.API/Controllers/AppointmentsController.cs`

#### POST /appointments — Créer un rendez-vous

```csharp
[HttpPost]
[Authorize]
public async Task<IActionResult> Create([FromBody] CreateAppointmentRequest request)
{
    var result = await _service.CreateAsync(CurrentUserId, request);
    return CreatedAtAction(nameof(GetById), new { id = result.Id }, Success(result, "Rendez-vous créé."));
}
```

**Ce que fait `CreateAsync`** (voir §6 pour le détail complet) :
1. Valide que la date est ≥ 30 min dans le futur
2. Charge le médecin et vérifie `IsAvailable = true`
3. Vérifie que le créneau tombe dans les disponibilités hebdomadaires
4. Calcule `EndTime = StartTime + ConsultationDurationMinutes`
5. Vérifie les conflits (anti-double-booking)
6. Crée en base dans une transaction
7. Notifie le médecin (async)
8. Retourne `AppointmentDetailDto`

#### PATCH /appointments/{id}/confirm — Médecin confirme

```csharp
[HttpPatch("{id:guid}/confirm")]
[Authorize(Roles = "Doctor")]
public async Task<IActionResult> Confirm(Guid id)
{
    var result = await _service.ConfirmAsync(id, CurrentUserId);
    return Success(result, "Rendez-vous confirmé.");
}
```

**Logique** : Vérifie que le médecin est bien le propriétaire. Passe de `Pending` → `Confirmed`. Notifie le patient.

#### PATCH /appointments/{id}/cancel — Annuler

```csharp
[HttpPatch("{id:guid}/cancel")]
[Authorize]
public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelAppointmentRequest request)
{
    var result = await _service.CancelAsync(id, CurrentUserId, request.Reason);
    return Success(result, "Rendez-vous annulé.");
}
```

**Règle métier** : L'annulation requiert au minimum 2 heures de préavis ET une raison d'au moins 10 caractères. Sinon `BusinessRuleException` → 422.

---

### DoctorsController

**Fichier** : `DoctorConnect.API/Controllers/DoctorsController.cs`

#### GET /doctors — Recherche paginée

```csharp
[HttpGet]
[OutputCache(Duration = 30)]  // Mis en cache 30 secondes
public async Task<IActionResult> Search([FromQuery] SearchDoctorsQuery query)
{
    var (doctors, totalCount) = await _service.SearchAsync(query);
    
    Response.Headers["X-Total-Count"] = totalCount.ToString();
    Response.Headers["X-Total-Pages"] = Math.Ceiling((double)totalCount / query.PageSize).ToString();
    
    return Success(doctors);
}
```

**Filtres supportés** : `specialtyId`, `city`, `searchTerm` (nom/clinique), `date` (disponibilité ce jour), `minRating`, `latitude`/`longitude` (pour tri distance), `sortBy` (Rating|Distance|Fee).

#### GET /doctors/{id}/slots — Créneaux disponibles

```csharp
[HttpGet("{id:guid}/slots")]
[OutputCache(Duration = 30)]
public async Task<IActionResult> GetSlots(Guid id, [FromQuery] string date)
{
    var slots = await _service.GetAvailableSlotsAsync(id, DateOnly.Parse(date));
    return Success(slots);
}
```

**Logique de génération des créneaux** (voir §6.3) :
1. Charge les disponibilités hebdomadaires du médecin pour ce jour de la semaine
2. Génère des intervalles de `ConsultationDurationMinutes` minutes
3. Pour chaque créneau : vérifie s'il est réservé (appointment overlap), bloqué (blocked time overlap), ou passé (comparaison avec UTC now)
4. Retourne la liste de `TimeSlotDto` avec les flags `isBooked`, `isBlocked`, `isPast`

---

### AdminStatsController

**Fichier** : `DoctorConnect.API/Controllers/AdminStatsController.cs`

#### GET /admin/stats — Dashboard admin

```csharp
[HttpGet]
[Authorize(Roles = "Admin")]
[OutputCache(Duration = 600)]  // 10 minutes de cache
public async Task<IActionResult> GetDashboardStats()
{
    var stats = await _statsService.GetDashboardStatsAsync();
    return Success(stats);
}
```

**Données retournées** :
- Nb de médecins (total, vérifiés, ce mois, dernier mois)
- Nb de patients (total, ce mois, dernier mois)
- Nb de rendez-vous (total, ce mois, taux de confirmation, taux de no-show)
- Revenus (ce mois, dernier mois, YTD)
- Sparklines des 30 derniers jours (nb RDV par jour)
- Top spécialités par volume

---

## 6. Services Application — La logique métier

### 6.1 AuthService

**Fichier** : `DoctorConnect.Application/Services/AuthService.cs`

#### Inscription médecin — Flux complet

```csharp
public async Task<AuthResponse> RegisterDoctorAsync(RegisterDoctorRequest request)
{
    // 1. Unicité : email, téléphone, numéro de licence
    if (await _uow.Users.IsEmailTakenAsync(request.Email))
        throw new ConflictException("Cet email est déjà utilisé.", "EMAIL_TAKEN");
    
    if (await _uow.Users.IsPhoneTakenAsync(request.PhoneNumber))
        throw new ConflictException("Ce numéro est déjà utilisé.", "PHONE_TAKEN");
    
    if (await _uow.Doctors.IsLicenseTakenAsync(request.LicenseNumber))
        throw new ConflictException("Ce numéro de licence est déjà enregistré.", "LICENSE_TAKEN");
    
    // 2. Existence de la spécialité
    var specialty = await _uow.Specialties.GetByIdAsync(request.SpecialtyId)
        ?? throw new NotFoundException("Spécialité introuvable.", "SPECIALTY_NOT_FOUND");
    
    // 3. Transaction : créer User + Doctor en atomique
    await _uow.ExecuteInTransactionAsync(async () =>
    {
        var user = new User
        {
            FirstName = request.FirstName, LastName = request.LastName,
            Email = request.Email, PhoneNumber = request.PhoneNumber,
            PasswordHash = _hasher.HashPassword(request.Password),
            Role = UserRole.Doctor, IsActive = true, IsEmailVerified = false
        };
        await _uow.Users.AddAsync(user);
        
        var doctor = new Doctor
        {
            UserId = user.Id, SpecialtyId = specialty.Id,
            LicenseNumber = request.LicenseNumber,
            IsVerified = false,  // Attend l'approbation admin
            IsAvailable = false,
        };
        await _uow.Doctors.AddAsync(doctor);
        
        await _uow.SaveChangesAsync();
    });
    
    // 4. Génération JWT
    var tokens = GenerateTokenPair(user);
    
    // 5. Notification admin (async, ne bloque pas la réponse)
    _ = Task.Run(() => _notificationService.NotifyAdminsNewDoctorAsync(doctor));
    
    return BuildAuthResponse(user, tokens);
}
```

#### OTP Password Reset — Mécanisme complet

```csharp
public async Task ForgotPasswordAsync(string phoneNumber)
{
    var user = await _uow.Users.FindByPhoneAsync(phoneNumber);
    if (user == null) return; // Silencieux : ne révèle pas l'existence du compte
    
    // Vérification cooldown (60 secondes entre deux envois)
    var cooldownKey = $"auth:otp_cooldown:{user.Id}";
    if (await _cache.GetAsync<bool>(cooldownKey)) return; // Silencieux
    
    // Génération OTP 6 chiffres
    var otp = new Random().Next(100000, 999999).ToString();
    
    // Stockage dans Redis : TTL 30 minutes
    await _cache.SetAsync($"auth:otp:{user.Id}", otp, TimeSpan.FromMinutes(30));
    
    // Cooldown 60 secondes
    await _cache.SetAsync(cooldownKey, true, TimeSpan.FromSeconds(60));
    
    // Envoi SMS via Twilio
    await _smsService.SendAsync(phoneNumber, $"Votre code DoctorConnect : {otp}");
}

public async Task ResetPasswordAsync(string phone, string otp, string newPassword)
{
    var user = await _uow.Users.FindByPhoneAsync(phone)
        ?? throw new NotFoundException("Utilisateur introuvable.");
    
    // Vérification tentatives (max 5)
    var attemptsKey = $"auth:otp_attempts:{user.Id}";
    var attempts = await _cache.GetAsync<int>(attemptsKey);
    if (attempts >= 5)
        throw new BusinessRuleException("Trop de tentatives. Demandez un nouvel OTP.", "OTP_LOCKED");
    
    // Récupère l'OTP depuis Redis
    var storedOtp = await _cache.GetAsync<string>($"auth:otp:{user.Id}");
    if (storedOtp == null)
        throw new BusinessRuleException("L'OTP a expiré.", "OTP_EXPIRED");
    
    // Incrémente les tentatives avant de vérifier
    await _cache.SetAsync(attemptsKey, attempts + 1, TimeSpan.FromMinutes(30));
    
    if (storedOtp != otp)
        throw new BusinessRuleException("Code OTP invalide.", "OTP_INVALID");
    
    // OTP valide → change le mot de passe
    user.PasswordHash = _hasher.HashPassword(newPassword);
    user.RefreshToken = null;         // Révoque toutes les sessions actives
    user.RefreshTokenExpiryTime = null;
    _uow.Users.Update(user);
    await _uow.SaveChangesAsync();
    
    // Nettoyage Redis
    await _cache.RemoveAsync($"auth:otp:{user.Id}");
    await _cache.RemoveAsync($"auth:otp_attempts:{user.Id}");
}
```

---

### 6.2 AppointmentService

**Fichier** : `DoctorConnect.Application/Services/AppointmentService.cs`

#### CreateAsync — La validation anti-double-booking

```csharp
public async Task<AppointmentDetailDto> CreateAsync(Guid patientUserId, CreateAppointmentRequest req)
{
    // 1. Validations temporelles
    var scheduledAt = req.ScheduledAt.ToUniversalTime();
    if (scheduledAt < DateTime.UtcNow.AddMinutes(30))
        throw new BusinessRuleException(
            "Le rendez-vous doit être planifié au moins 30 minutes dans le futur.",
            "APPOINTMENT_TOO_SOON");
    
    // 2. Chargement patient
    var patient = await _uow.Patients.GetByUserIdAsync(patientUserId)
        ?? throw new NotFoundException("Profil patient introuvable.");
    
    // 3. Chargement médecin avec ses disponibilités
    var doctor = await _uow.Doctors.GetWithAvailabilitiesAsync(req.DoctorId)
        ?? throw new NotFoundException("Médecin introuvable.");
    
    if (!doctor.IsAvailable)
        throw new BusinessRuleException("Ce médecin n'est pas disponible.", "DOCTOR_UNAVAILABLE");
    
    // 4. Vérification du créneau dans les disponibilités hebdomadaires
    var date = DateOnly.FromDateTime(scheduledAt);
    var startTime = TimeOnly.FromDateTime(scheduledAt);
    var endTime = startTime.AddMinutes(doctor.ConsultationDurationMinutes);
    var dayOfWeek = scheduledAt.DayOfWeek;
    
    var availabilityWindow = doctor.Availabilities
        .FirstOrDefault(a => a.DayOfWeek == dayOfWeek && a.IsActive
                          && a.StartTime <= startTime && a.EndTime >= endTime);
    
    if (availabilityWindow == null)
        throw new BusinessRuleException(
            "Ce créneau n'est pas dans les disponibilités du médecin.",
            "SLOT_NOT_AVAILABLE");
    
    // 5. Vérification des plages bloquées (vacances, urgences)
    var isBlocked = doctor.BlockedTimes.Any(bt =>
        bt.StartUtc <= scheduledAt && bt.EndUtc >= scheduledAt.AddMinutes(doctor.ConsultationDurationMinutes));
    
    if (isBlocked)
        throw new BusinessRuleException("Le médecin est indisponible sur cette plage.", "DOCTOR_BLOCKED");
    
    // 6. Anti-double-booking (vérification d'overlap en base)
    var hasConflict = await _uow.Appointments.HasConflictAsync(
        req.DoctorId, date, startTime, endTime);
    
    if (hasConflict)
        throw new ConflictException(
            "Ce créneau vient d'être réservé par un autre patient.", "SLOT_CONFLICT");
    
    // 7. Création en transaction (retry-safe grâce à la stratégie EF SQL Server)
    AppointmentDetailDto result = null!;
    await _uow.ExecuteInTransactionAsync(async () =>
    {
        var appointment = new Appointment
        {
            PatientId = patient.UserId, DoctorId = req.DoctorId,
            AppointmentDate = date, StartTime = startTime, EndTime = endTime,
            Status = AppointmentStatus.Pending,
            ReasonForVisit = req.ReasonForVisit,
            IsVirtual = req.IsVirtual, IsFirstVisit = req.IsFirstVisit,
            Fee = doctor.ConsultationFee
        };
        
        await _uow.Appointments.AddAsync(appointment);
        await _uow.SaveChangesAsync();
        
        // Recharge avec toutes les relations pour le DTO
        var full = await _uow.Appointments.GetWithDetailsAsync(appointment.Id);
        result = full!.ToDetailDto();
    });
    
    // 8. Invalidation du cache
    await _cache.RemoveByPrefixAsync($"patient:{patient.UserId}:appointments");
    await _cache.RemoveByPrefixAsync($"doctor:{req.DoctorId}:appointments");
    await _cache.RemoveAsync($"slots:doctor:{req.DoctorId}:date:{date}");
    
    // 9. Notification (fire-and-forget — ne bloque pas la réponse)
    _ = _notificationService.DispatchAsync(
        doctor.UserId, NotificationType.AppointmentCreated,
        NotificationChannel.InApp, new { PatientName = patient.User!.FullName }, result.Id);
    
    return result;
}
```

#### HasConflictAsync — Requête SQL d'overlap

```csharp
// Dans AppointmentRepository
public async Task<bool> HasConflictAsync(Guid doctorId, DateOnly date, TimeOnly start, TimeOnly end)
{
    return await _context.Appointments
        .Where(a =>
            a.DoctorId == doctorId &&
            a.AppointmentDate == date &&
            a.Status != AppointmentStatus.Cancelled &&
            a.Status != AppointmentStatus.NoShow &&
            // Chevauchement : début < fin existante ET fin > début existant
            a.StartTime < end && a.EndTime > start
        )
        .AnyAsync();
}
```

**L'index filtré SQL** (`WHERE Status NOT IN (2, 4)`) rend cette requête très efficace car il exclut les RDV annulés/no-show de l'index.

---

### 6.3 DoctorService — Génération des créneaux

**Fichier** : `DoctorConnect.Application/Services/DoctorService.cs`

```csharp
public async Task<List<TimeSlotDto>> GetAvailableSlotsAsync(Guid doctorId, DateOnly date)
{
    var cacheKey = $"slots:doctor:{doctorId}:date:{date:yyyy-MM-dd}";
    var cached = await _cache.GetAsync<List<TimeSlotDto>>(cacheKey);
    if (cached != null) return cached;
    
    // Charge médecin + ses disponibilités + rendez-vous du jour + plages bloquées
    var doctor = await _uow.Doctors.GetWithAvailabilitiesAsync(doctorId)
        ?? throw new NotFoundException("Médecin introuvable.");
    
    var appointments = await _uow.Appointments.GetByDoctorForDateAsync(doctorId, date);
    var blockedTimes = doctor.BlockedTimes.Where(bt =>
        bt.StartUtc.Date <= date.ToDateTime(TimeOnly.MinValue) &&
        bt.EndUtc.Date >= date.ToDateTime(TimeOnly.MinValue));
    
    // Trouve les fenêtres de disponibilité pour ce jour de la semaine
    var windows = doctor.Availabilities
        .Where(a => a.DayOfWeek == date.DayOfWeek && a.IsActive)
        .ToList();
    
    var slots = new List<TimeSlotDto>();
    var now = TimeOnly.FromDateTime(DateTime.UtcNow);
    var isToday = date == DateOnly.FromDateTime(DateTime.UtcNow);
    
    // Génère les créneaux pour chaque fenêtre de disponibilité
    foreach (var window in windows)
    {
        var current = window.StartTime;
        
        while (current.AddMinutes(doctor.ConsultationDurationMinutes) <= window.EndTime)
        {
            var slotEnd = current.AddMinutes(doctor.ConsultationDurationMinutes);
            
            // Vérifie si ce créneau est déjà réservé
            var isBooked = appointments.Any(a =>
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.NoShow &&
                a.StartTime < slotEnd && a.EndTime > current);
            
            // Vérifie si ce créneau est bloqué (vacation, urgence...)
            var slotUtcStart = date.ToDateTime(current, DateTimeKind.Utc);
            var slotUtcEnd = date.ToDateTime(slotEnd, DateTimeKind.Utc);
            var isBlocked = blockedTimes.Any(bt =>
                bt.StartUtc < slotUtcEnd && bt.EndUtc > slotUtcStart);
            
            // Vérifie si le créneau est dans le passé (uniquement pour aujourd'hui)
            var isPast = isToday && current < now;
            
            slots.Add(new TimeSlotDto
            {
                StartTime = current.ToString("HH:mm"),
                EndTime = slotEnd.ToString("HH:mm"),
                IsAvailable = !isBooked && !isBlocked && !isPast,
                IsBooked = isBooked,
                IsBlocked = isBlocked,
                IsPast = isPast
            });
            
            current = slotEnd; // Passe au créneau suivant
        }
    }
    
    // Cache 30 secondes (créneaux se réservent vite)
    await _cache.SetAsync(cacheKey, slots, TimeSpan.FromSeconds(30));
    return slots;
}
```

---

### 6.4 NotificationService — Multi-canal

**Fichier** : `DoctorConnect.Application/Services/NotificationService.cs`

```csharp
public async Task DispatchAsync(
    Guid userId, 
    NotificationType type, 
    NotificationChannel channel,
    object tokens,          // Tokens pour le template (ex: { DoctorName: "Ben Ali" })
    Guid? appointmentId = null)
{
    // 1. Charge les préférences de l'utilisateur
    var user = await _uow.Users.GetByIdAsync(userId);
    var prefs = DeserializePreferences(user!.NotificationPreferencesJson);
    
    // 2. Construit le message depuis le template
    var message = await _templateService.GetTemplateAsync(type, prefs.Language, tokens);
    
    // 3. Crée l'enregistrement en base (pour l'historique)
    var notification = new Notification
    {
        UserId = userId, Type = type, Channel = channel,
        Message = message, AppointmentId = appointmentId,
        IsSent = false, IsRead = false, RetryCount = 0
    };
    await _uow.Notifications.AddAsync(notification);
    await _uow.SaveChangesAsync();
    
    // 4. Exécute la livraison selon le canal
    await ExecuteDeliveryAsync(notification, user, prefs);
}

private async Task ExecuteDeliveryAsync(Notification notif, User user, NotificationPrefs prefs)
{
    try
    {
        switch (notif.Channel)
        {
            case NotificationChannel.SMS when prefs.SmsEnabled && user.PhoneNumber != null:
                await _smsService.SendAsync(user.PhoneNumber, notif.Message);
                break;
            
            case NotificationChannel.Email when prefs.EmailEnabled && user.Email != null:
                await _emailService.SendAsync(user.Email, "DoctorConnect", notif.Message);
                break;
            
            case NotificationChannel.InApp:
            case NotificationChannel.Push:
                // Push via SignalR WebSocket
                await _signalRNotifier.NotifyUserAsync(user.Id.ToString(), notif);
                break;
        }
        
        notif.IsSent = true;
        notif.SentAt = DateTime.UtcNow;
    }
    catch (Exception ex)
    {
        // Enregistre l'erreur pour le retry service
        notif.FailureReason = ex.Message;
        notif.RetryCount++;
        _logger.LogWarning(ex, "Notification delivery failed for user {UserId}", user.Id);
    }
    finally
    {
        _uow.Notifications.Update(notif);
        await _uow.SaveChangesAsync();
    }
}
```

---

## 7. Repositories et Unit of Work

### Pattern Unit of Work — Pourquoi ?

Le Unit of Work garantit que **tous les changements d'une opération sont sauvegardés ensemble** (ou pas du tout). Il expose les repositories comme propriétés.

**Fichier** : `DoctorConnect.Infrastructure/UnitOfWork/UnitOfWork.cs`

```csharp
public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    
    // Repositories lazily initialized
    private IAppointmentRepository? _appointments;
    private IDoctorRepository? _doctors;
    // ...
    
    public IAppointmentRepository Appointments =>
        _appointments ??= new AppointmentRepository(_context);
    
    public IDoctorRepository Doctors =>
        _doctors ??= new DoctorRepository(_context);
    
    // Sauvegarde tous les changements en mémoire vers la base
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
    
    // Transaction atomique avec retry SQL Server intégré
    public async Task ExecuteInTransactionAsync(Func<Task> operation)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await operation();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }
}
```

### GenericRepository — Base commune

**Fichier** : `DoctorConnect.Infrastructure/Repositories/GenericRepository.cs`

```csharp
public class GenericRepository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<T> _set;
    
    public GenericRepository(ApplicationDbContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }
    
    public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _set.FirstOrDefaultAsync(e => e.Id == id, ct);
        // Le filtre IsDeleted = false est appliqué automatiquement par EF (query filter global)
    
    public async Task AddAsync(T entity, CancellationToken ct = default)
        => await _set.AddAsync(entity, ct);
    
    public void Update(T entity)
        => _set.Update(entity);
    
    public async Task<IReadOnlyList<T>> FindAsync(
        Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => await _set.Where(predicate).ToListAsync(ct);
}
```

### AppointmentRepository — Requêtes spécialisées

**Fichier** : `DoctorConnect.Infrastructure/Repositories/AppointmentRepository.cs`

```csharp
// Tous les RDV non-annulés d'un médecin pour une date donnée
public async Task<List<Appointment>> GetByDoctorForDateAsync(Guid doctorId, DateOnly date)
    => await _set
        .Where(a => a.DoctorId == doctorId && a.AppointmentDate == date
                 && a.Status != AppointmentStatus.Cancelled
                 && a.Status != AppointmentStatus.NoShow)
        .OrderBy(a => a.StartTime)
        .ToListAsync();

// RDV confirmés dont l'heure est dépassée (pour NoShowDetectionService)
public async Task<List<Appointment>> GetConfirmedExpiredAsync(int gracePeriodMinutes)
{
    var now = DateTime.UtcNow;
    return await _set
        .Include(a => a.Patient).ThenInclude(p => p.User)
        .Include(a => a.Doctor).ThenInclude(d => d.User)
        .Where(a => a.Status == AppointmentStatus.Confirmed
                 && a.AppointmentDate.ToDateTime(a.StartTime.Add(TimeSpan.FromMinutes(gracePeriodMinutes)))
                    < now)
        .ToListAsync();
}

// RDV à rappeler dans les 24-25 prochaines heures
public async Task<List<Appointment>> GetUpcomingReminderableAsync(DateTime windowEnd)
{
    var windowStart = DateTime.UtcNow.AddHours(24);
    return await _set
        .Include(a => a.Doctor).ThenInclude(d => d.User)
        .Include(a => a.Patient).ThenInclude(p => p.User)
        .Where(a => a.Status == AppointmentStatus.Confirmed
                 && a.ReminderSentAt == null  // Pas encore envoyé
                 && a.AppointmentDate.ToDateTime(a.StartTime) >= windowStart
                 && a.AppointmentDate.ToDateTime(a.StartTime) <= windowEnd)
        .ToListAsync();
}
```

---

## 8. Entity Framework Core et la base de données

### ApplicationDbContext

**Fichier** : `DoctorConnect.Infrastructure/Data/ApplicationDbContext.cs`

#### Override de SaveChanges — Soft Deletes automatiques

```csharp
public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
{
    foreach (var entry in ChangeTracker.Entries<BaseEntity>())
    {
        switch (entry.State)
        {
            case EntityState.Added:
                entry.Entity.CreatedAt = DateTime.UtcNow;
                break;
            
            case EntityState.Modified:
                entry.Entity.UpdatedAt = DateTime.UtcNow;
                
                // Empêche la modification de CreatedAt après insertion
                entry.Property(nameof(BaseEntity.CreatedAt)).IsModified = false;
                break;
            
            case EntityState.Deleted:
                // INTERCEPTE les suppressions → soft delete
                entry.State = EntityState.Modified;  // Ne supprime pas vraiment
                entry.Entity.IsDeleted = true;        // Marque comme supprimé
                entry.Entity.UpdatedAt = DateTime.UtcNow;
                break;
        }
    }
    
    return await base.SaveChangesAsync(ct);
}
```

#### Query Filters globaux — Soft Deletes transparents

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Appliqué automatiquement à TOUTES les requêtes sur ces entités
    // Équivalent de WHERE IsDeleted = 0 sur chaque SELECT
    modelBuilder.Entity<User>().HasQueryFilter(e => !e.IsDeleted);
    modelBuilder.Entity<Doctor>().HasQueryFilter(e => !e.IsDeleted);
    modelBuilder.Entity<Appointment>().HasQueryFilter(e => !e.IsDeleted);
    modelBuilder.Entity<Review>().HasQueryFilter(e => !e.IsDeleted);
    // etc. pour toutes les entités héritant de BaseEntity
    
    // Pour bypasser (admin, reporting) :
    // _context.Doctors.IgnoreQueryFilters().Where(...)
    
    // Configurations spécifiques via fichiers séparés
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
}
```

### Configurations d'entités

**Fichier** : `DoctorConnect.Infrastructure/Data/Configurations/AppointmentConfiguration.cs`

```csharp
public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.HasKey(a => a.Id);
        
        // GUID séquentiels pour réduire la fragmentation des index
        builder.Property(a => a.Id)
            .HasDefaultValueSql("NEWSEQUENTIALID()");
        
        // Token de concurrence optimiste (SQL Server rowversion)
        // EF lance DbUpdateConcurrencyException si RowVersion ne correspond pas
        builder.Property(a => a.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();
        
        // Index filtré pour les vérifications de conflits
        // Exclut Cancelled (2) et NoShow (4) pour les performances
        builder.HasIndex(a => new { a.DoctorId, a.AppointmentDate, a.StartTime, a.EndTime })
            .HasFilter("Status NOT IN (2, 4)")
            .HasDatabaseName("IX_Appointments_DoctorSlot_Active");
        
        // Relations
        builder.HasOne(a => a.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
```

**Fichier** : `DoctorConnect.Infrastructure/Data/Configurations/DoctorConfiguration.cs`

```csharp
public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        // Index unique filtré sur LicenseNumber (NULL exclus)
        builder.HasIndex(d => d.LicenseNumber)
            .IsUnique()
            .HasFilter("[LicenseNumber] IS NOT NULL");
        
        // Précision monétaire
        builder.Property(d => d.ConsultationFee).HasPrecision(10, 2);
        builder.Property(d => d.Rating).HasPrecision(3, 2);
        
        // Relations avec User
        builder.HasOne(d => d.User)
            .WithOne(u => u.Doctor)
            .HasForeignKey<Doctor>(d => d.UserId);
    }
}
```

### DbSeeder — Données initiales

**Fichier** : `DoctorConnect.Infrastructure/Data/DbSeeder.cs`

```csharp
public static async Task SeedAsync(ApplicationDbContext context, ...)
{
    // Compte admin
    var admin = new User {
        FirstName = "Admin", LastName = "DoctorConnect",
        Email = "admin@doctorconnect.tn",
        PasswordHash = hasher.HashPassword("Admin@123456"),
        Role = UserRole.Admin, IsActive = true, IsEmailVerified = true
    };
    context.Users.Add(admin);
    
    // Spécialités médicales (français + arabe)
    var specialties = new[]
    {
        new Specialty { Code = "CARDIO",   NameFr = "Cardiologie",   NameAr = "أمراض القلب" },
        new Specialty { Code = "DERMATO",  NameFr = "Dermatologie",  NameAr = "الأمراض الجلدية" },
        new Specialty { Code = "GYNECO",   NameFr = "Gynécologie",   NameAr = "أمراض النساء" },
        new Specialty { Code = "PEDIATRIE",NameFr = "Pédiatrie",     NameAr = "طب الأطفال" },
        new Specialty { Code = "ORTHO",    NameFr = "Orthopédie",    NameAr = "العظام" },
        // ... 20+ spécialités
    };
    context.Specialties.AddRange(specialties);
    
    // Paramètres système par défaut
    var settings = new[]
    {
        new SystemSetting { Key = "MaintenanceMode.IsEnabled", Value = "false", Category = "General" },
        new SystemSetting { Key = "Booking.MinAdvanceMinutes", Value = "30", Category = "Booking" },
        new SystemSetting { Key = "Booking.MaxDaysAhead", Value = "90", Category = "Booking" },
        new SystemSetting { Key = "Notifications.SmsEnabled", Value = "true", Category = "Notifications" },
        // ...
    };
    context.SystemSettings.AddRange(settings);
    
    await context.SaveChangesAsync();
}
```

---

## 9. Caching (Redis)

**Fichier** : `DoctorConnect.Infrastructure/Caching/CacheService.cs`

### Implémentation

```csharp
public class CacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    
    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        var bytes = await _cache.GetAsync(key, ct);
        if (bytes == null) return default;
        return JsonSerializer.Deserialize<T>(bytes, _jsonOptions);
    }
    
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, _jsonOptions);
        var options = new DistributedCacheEntryOptions {
            AbsoluteExpirationRelativeToNow = expiry ?? TimeSpan.FromMinutes(10)
        };
        await _cache.SetAsync(key, bytes, options, ct);
    }
    
    public async Task RemoveAsync(string key, CancellationToken ct = default)
        => await _cache.RemoveAsync(key, ct);
}
```

### Stratégie de cache par domaine

| Clé de cache | TTL | Invalidé quand |
|---|---|---|
| `specialties:all` | 30 min | Spécialité créée/modifiée/supprimée |
| `doctor:{id}:detail` | 10 min | Profil médecin mis à jour |
| `slots:doctor:{id}:date:{date}` | 30 sec | RDV créé/annulé, disponibilité modifiée, plage bloquée |
| `doctors:search:p{n}:...` | 5 min | Médecin créé/supprimé/vérifié |
| `patient:{id}:appointments:p{n}` | 5 min | RDV créé/annulé/complété |
| `appointment:{id}` | 5 min | RDV modifié/annulé/confirmé |
| `admin:stats:dashboard` | 10 min | RDV créé/complété, médecin vérifié |
| `home:stats` | 10 min | Médecin/patient créé |
| `auth:otp:{userId}` | 30 min | ForgotPassword envoyé |
| `auth:otp_cooldown:{userId}` | 60 sec | ForgotPassword envoyé |

### Pattern cache-aside (utilisé partout)

```csharp
// Toujours le même pattern :
var cacheKey = $"doctor:{doctorId}:detail";
var cached = await _cache.GetAsync<DoctorDetailDto>(cacheKey);
if (cached != null) return cached; // HIT : retourne immédiatement

// MISS : charge depuis la base
var doctor = await _uow.Doctors.GetWithDetailsAsync(doctorId);
var dto = doctor.ToDetailDto();

// Stocke pour les prochains appels
await _cache.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(10));
return dto;
```

---

## 10. Chiffrement des données sensibles

**Fichier** : `DoctorConnect.Infrastructure/Security/DataProtectionService.cs`

### Algorithme : AES-256-GCM

AES-GCM fournit à la fois **le chiffrement ET l'authentification** (vérifie que les données n'ont pas été altérées).

```csharp
public string? Encrypt(string? plaintext)
{
    if (string.IsNullOrEmpty(plaintext)) return null;
    
    // 1. Nonce aléatoire de 12 octets (unique par opération)
    var nonce = new byte[12];
    RandomNumberGenerator.Fill(nonce);
    
    var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
    var ciphertext = new byte[plaintextBytes.Length];
    var tag = new byte[16]; // Tag d'authentification (détecte toute modification)
    
    // 2. Chiffrement
    using var aes = new AesGcm(_key, 16);
    aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);
    
    // 3. Concatène nonce (12) + tag (16) + ciphertext → encode Base64
    var combined = new byte[12 + 16 + ciphertext.Length];
    Buffer.BlockCopy(nonce, 0, combined, 0, 12);
    Buffer.BlockCopy(tag, 0, combined, 12, 16);
    Buffer.BlockCopy(ciphertext, 0, combined, 28, ciphertext.Length);
    
    return Convert.ToBase64String(combined);
}

public string? Decrypt(string? cipherBase64)
{
    if (string.IsNullOrEmpty(cipherBase64)) return null;
    
    try
    {
        var combined = Convert.FromBase64String(cipherBase64);
        
        // Extrait les composants
        var nonce = combined[..12];           // Premiers 12 octets
        var tag = combined[12..28];           // Octets 12-28
        var ciphertext = combined[28..];      // Reste
        
        var plaintext = new byte[ciphertext.Length];
        
        using var aes = new AesGcm(_key, 16);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);
        // Si le tag est invalide (données corrompues ou modifiées) → exception
        
        return Encoding.UTF8.GetString(plaintext);
    }
    catch
    {
        return null; // Données corrompues ou mauvaise clé
    }
}
```

**Utilisé pour** : `Patient.MedicalHistory` — le JSON de l'historique médical est chiffré avant d'être persisté en base.

```csharp
// PatientService.UpdateMedicalHistoryAsync()
var serialized = JsonSerializer.Serialize(request.ToEntity());
var encrypted = _dataProtection.Encrypt(serialized);
patient.MedicalHistory = encrypted;

// PatientService.GetMedicalHistoryAsync()
var decrypted = _dataProtection.Decrypt(patient.MedicalHistory);
return JsonSerializer.Deserialize<MedicalHistoryDto>(decrypted);
```

---

## 11. Système de notifications multi-canal

### Architecture

```
Service applicatif (ex: AppointmentService)
    ↓ appelle
NotificationService.DispatchAsync(userId, type, channel, tokens, appointmentId)
    ↓
NotificationTemplateService.GetTemplateAsync(type, language, tokens)
    → "Rappel: RDV avec Dr. Ben Ali le 20/05 à 14h30"
    ↓
Crée enregistrement Notification en base
    ↓ selon channel
    ├── SMS → TwilioSmsService.SendAsync(phone, message)
    ├── Email → SendGridEmailService.SendAsync(email, subject, htmlBody)
    └── InApp/Push → HubContextSignalRNotifier.NotifyUserAsync(userId, notification)
                         ↓
                     WebSocket → Client Angular
                         ↓
                     UserNotificationsService reçoit 'NewNotification'
                         ↓
                     notifications signal mis à jour
                         ↓
                     Badge de la cloche + 1
```

### SignalR Hub

**Fichier** : `DoctorConnect.API/Hubs/NotificationHub.cs`

```csharp
[Authorize]  // Connexion WebSocket requiert un JWT valide
public class NotificationHub : Hub
{
    // Les clients rejoignent automatiquement leur groupe personnel (par userId)
    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier!;
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");
        await base.OnConnectedAsync();
    }
    
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier!;
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user:{userId}");
        await base.OnDisconnectedAsync(exception);
    }
}
```

**Fichier** : `DoctorConnect.API/Hubs/HubContextSignalRNotifier.cs`

```csharp
public class HubContextSignalRNotifier : ISignalRNotifier
{
    private readonly IHubContext<NotificationHub> _hubContext;
    
    // Envoie une notification à TOUS les onglets/appareils connectés d'un utilisateur
    public async Task NotifyUserAsync(string userId, NotificationDto notification, CancellationToken ct = default)
    {
        await _hubContext.Clients
            .Group($"user:{userId}")
            .SendAsync("NewNotification", notification, ct);
    }
}
```

---

## 12. Services de fond (Background Services)

### AppointmentReminderService

**Fichier** : `DoctorConnect.API/BackgroundServices/AppointmentReminderService.cs`

```csharp
public class AppointmentReminderService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await SendRemindersAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken); // Toutes les heures
        }
    }
    
    private async Task SendRemindersAsync(CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var notifService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        
        // Fenêtre : RDV dans 24-25 heures (évite les doublons avec la fenêtre horaire)
        var windowEnd = DateTime.UtcNow.AddHours(25);
        
        // RDV confirmés sans rappel envoyé dans la fenêtre
        var appointments = await uow.Appointments.GetUpcomingReminderableAsync(windowEnd);
        
        foreach (var appt in appointments)
        {
            await notifService.DispatchAsync(
                appt.Patient.UserId,
                NotificationType.AppointmentReminder,
                NotificationChannel.SMS,
                new { 
                    DoctorName = appt.Doctor.User!.FullName,
                    Date = appt.AppointmentDate.ToString("dddd d MMMM", new CultureInfo("fr-FR")),
                    Time = appt.StartTime.ToString("HH:mm")
                },
                appt.Id
            );
            
            // Marque comme rappel envoyé
            appt.ReminderSentAt = DateTime.UtcNow;
            uow.Appointments.Update(appt);
        }
        
        await uow.SaveChangesAsync();
    }
}
```

### NoShowDetectionService

**Fichier** : `DoctorConnect.API/BackgroundServices/NoShowDetectionService.cs`

```csharp
protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    while (!stoppingToken.IsCancellationRequested)
    {
        await DetectNoShowsAsync(stoppingToken);
        await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken); // Toutes les 15 min
    }
}

private async Task DetectNoShowsAsync(CancellationToken ct)
{
    // RDV confirmés dont l'heure est dépassée de plus de 30 minutes
    const int gracePeriodMinutes = 30;
    var expired = await _uow.Appointments.GetConfirmedExpiredAsync(gracePeriodMinutes);
    
    foreach (var appt in expired)
    {
        appt.Status = AppointmentStatus.NoShow;
        _uow.Appointments.Update(appt);
        
        // Notifie patient et médecin (fire-and-forget)
        _ = _notifService.DispatchAsync(appt.Patient.UserId, NotificationType.AppointmentCancelled, ...);
        _ = _notifService.DispatchAsync(appt.Doctor.UserId, NotificationType.AppointmentCancelled, ...);
    }
    
    await _uow.SaveChangesAsync();
}
```

### FailedNotificationRetryService

**Fichier** : `DoctorConnect.API/BackgroundServices/FailedNotificationRetryService.cs`

```csharp
// Toutes les 30 minutes, réessaie les notifications échouées (max 3 tentatives)
private async Task RetryFailedAsync(CancellationToken ct)
{
    var failed = await _uow.Notifications
        .FindAsync(n => !n.IsSent && n.RetryCount < 3);
    
    foreach (var notif in failed)
    {
        try
        {
            await ExecuteDeliveryAsync(notif, ct);
            notif.IsSent = true;
            notif.SentAt = DateTime.UtcNow;
        }
        catch
        {
            notif.RetryCount++;
            if (notif.RetryCount >= 3)
                _logger.LogError("Notification {Id} failed after 3 retries", notif.Id);
        }
    }
    
    await _uow.SaveChangesAsync();
}
```

---

## 13. Audit et traçabilité

**Fichier** : `DoctorConnect.Infrastructure/Audit/AuditService.cs`

```csharp
public async Task LogAsync(
    string action, 
    string entityType, 
    string entityId,
    object? oldValue = null,
    object? newValue = null,
    bool isSuccess = true,
    string? errorMessage = null)
{
    try
    {
        var auditLog = new AuditLog
        {
            Timestamp = DateTime.UtcNow,
            UserId = GetCurrentUserId(),
            UserEmail = GetCurrentUserEmail(),
            UserRole = GetCurrentUserRole(),
            Action = action,             // Ex: "VERIFY_DOCTOR", "DELETE_USER", "DEACTIVATE"
            EntityType = entityType,     // Ex: "Doctor", "User", "Appointment"
            EntityId = entityId,         // L'ID de l'entité concernée
            OldValue = oldValue != null ? JsonSerializer.Serialize(oldValue) : null,
            NewValue = newValue != null ? JsonSerializer.Serialize(newValue) : null,
            IpAddress = GetClientIpAddress(),   // Respecte X-Forwarded-For
            UserAgent = GetUserAgent()[..500],  // Tronqué à 500 chars
            CorrelationId = GetCorrelationId(),  // Lien avec les logs de requête
            IsSuccess = isSuccess,
            ErrorMessage = errorMessage
        };
        
        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();
    }
    catch (Exception ex)
    {
        // Ne jamais laisser un échec d'audit impacter la réponse métier
        _logger.LogWarning(ex, "Failed to write audit log for action {Action}", action);
    }
}
```

**Exemple d'utilisation dans AdminUsersService** :

```csharp
public async Task DeactivateAsync(Guid userId, Guid adminId, string reason)
{
    var user = await GetByIdAsync(userId);
    var oldState = new { user.IsActive, user.UpdatedAt };
    
    user.IsActive = false;
    _uow.Users.Update(user);
    await _uow.SaveChangesAsync();
    
    // Log l'action avec avant/après
    await _auditService.LogAsync(
        action: "DEACTIVATE_USER",
        entityType: "User",
        entityId: userId.ToString(),
        oldValue: oldState,
        newValue: new { user.IsActive, Reason: reason, DeactivatedBy: adminId }
    );
}
```

---

## 14. Gestion des erreurs

### Exceptions du domaine

**Fichier** : `DoctorConnect.Domain/Exceptions/`

```csharp
// Classe de base
public abstract class DomainException : Exception
{
    public string Code { get; }
    protected DomainException(string message, string code) : base(message)
        => Code = code;
}

// Entité non trouvée → 404
public class NotFoundException : DomainException
{
    public NotFoundException(string message, string code = "NOT_FOUND")
        : base(message, code) { }
}

// Conflit de données → 409
public class ConflictException : DomainException { ... }

// Règle métier violée → 422
public class BusinessRuleException : DomainException { ... }

// Non authentifié → 401
public class UnauthorizedException : DomainException { ... }

// Accès interdit → 403
public class ForbiddenException : DomainException { ... }

// Erreurs de validation → 400 avec dictionnaire de champs
public class ValidationException : DomainException
{
    public Dictionary<string, string[]> Errors { get; }
    public ValidationException(string message, Dictionary<string, string[]> errors)
        : base(message, "VALIDATION_ERROR") => Errors = errors;
}
```

### Format de réponse d'erreur

```json
{
  "success": false,
  "code": "SLOT_CONFLICT",
  "message": "Ce créneau vient d'être réservé par un autre patient.",
  "traceId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "validationErrors": null
}

// Pour une erreur de validation (400) :
{
  "success": false,
  "code": "VALIDATION_ERROR",
  "message": "Les données soumises sont invalides.",
  "traceId": "...",
  "validationErrors": {
    "email": ["L'email est requis", "L'email doit être valide"],
    "password": ["Le mot de passe doit contenir au moins 8 caractères"]
  }
}
```

---

## 15. Flux de données complets (bout en bout)

### 15.1 "Un patient se connecte"

```
Client Angular : POST /api/v1/auth/login
{ email: "patient@example.com", password: "MonMotDePasse1!" }

─── Pipeline Middleware ───────────────────────────────────────
↓ ResponseCompression : prêt à compresser la réponse
↓ CorrelationId : génère X-Correlation-ID: "a3f9c12d..."
↓ SecurityHeaders : prépare les en-têtes de sécurité
↓ ExceptionMiddleware : prêt à attraper les exceptions
↓ RequestLogging : démarre le chrono
↓ RateLimiter : vérifie AuthPolicy (5 req/min) ─── PEUT RETOURNER 429 ───

─── AuthController.Login() ────────────────────────────────────
↓ [FromBody] LoginRequest validé par DataAnnotations
↓ authService.LoginAsync(request)

─── AuthService.LoginAsync() ──────────────────────────────────
↓ uow.Users.FindByEmailOrPhoneAsync("patient@example.com")
  → SELECT * FROM Users WHERE (Email = @email OR PhoneNumber = @email)
    AND IsDeleted = 0
  → User trouvé

↓ Vérifications :
  - user.IsActive = true ✓
  - bcryptHasher.VerifyPassword("MonMotDePasse1!", user.PasswordHash) ✓

↓ jwtService.GenerateAccessToken(user)
  → JWT signé HS256, expire dans 15 min
  → Claims : sub, email, given_name, family_name, role="Patient", is_active, jti

↓ jwtService.GenerateRefreshToken()
  → 64 octets aléatoires → base64

↓ user.RefreshToken = token
↓ user.RefreshTokenExpiryTime = UtcNow + 7 jours
↓ user.RefreshTokenIssuedAt = UtcNow (si null, sinon inchangé)
↓ uow.SaveChangesAsync()
  → UPDATE Users SET RefreshToken=..., RefreshTokenExpiryTime=... WHERE Id=...

↓ Retourne AuthResponse { accessToken, refreshToken, expiresAt, user }

─── Retour au Controller ───────────────────────────────────────
↓ return Ok(new ApiResponse { Success=true, Data=authResponse, ... })

─── Pipeline Middleware (remonte) ──────────────────────────────
↑ RequestLogging : log "HTTP POST /auth/login 200 in 87ms"
↑ SecurityHeaders : ajoute X-Frame-Options, HSTS, etc.
↑ CorrelationId : ajoute X-Correlation-ID dans la réponse
↑ ResponseCompression : compresse si le client accepte gzip

─── Client Angular ─────────────────────────────────────────────
← 200 OK
{ success: true, data: { accessToken, refreshToken, expiresAt, user } }

→ tokenService.setAccessToken(accessToken)   // En mémoire
→ tokenService.setRefreshToken(refreshToken) // localStorage
→ authService.currentUser.set(userInfo)      // Signal mis à jour
→ Tous les composants abonnés se re-rendent
→ router.navigate(['/dashboard'])
```

---

### 15.2 "Un médecin configure son planning"

```
Client Angular : PUT /api/v1/doctors/{id}/schedule
Authorization: Bearer eyJhb...
Body: {
  "slots": [
    { "dayOfWeek": 1, "startTime": "08:00", "endTime": "12:00" },  // Lundi matin
    { "dayOfWeek": 1, "startTime": "14:00", "endTime": "18:00" },  // Lundi après-midi
    { "dayOfWeek": 3, "startTime": "09:00", "endTime": "17:00" },  // Mercredi journée
  ]
}

─── Middleware ─────────────────────────────────────────────────
↓ Authentication : JWT validé → HttpContext.User peuplé avec les claims
↓ Authorization : role = "Doctor" ✓ (correspond à [Authorize(Roles="Doctor")])

─── DoctorsController.SetSchedule() ───────────────────────────
↓ CurrentUserId extrait du claim "sub"
↓ doctorService.SetScheduleAsync(doctorId, currentUserId, request)

─── DoctorService.SetScheduleAsync() ──────────────────────────
↓ Charge le médecin depuis la base
↓ Vérifie ownership : doctor.UserId == requestingUserId (sécurité)
  → Sinon ForbiddenException → 403

↓ Validation des slots :
  - Pas de chevauchement sur le même jour de la semaine
  - StartTime < EndTime pour chaque slot
  
↓ uow.ExecuteInTransactionAsync(async () => {
    // Suppression atomique des anciens + insertion des nouveaux
    
    // 1. Soft-delete tous les slots existants
    var existingSlots = await uow.Availabilities.GetByDoctorIdAsync(doctorId);
    foreach (var slot in existingSlots)
    {
        slot.IsDeleted = true; // SaveChanges intercept → IsDeleted = true
    }
    
    // 2. Insertion des nouveaux slots
    foreach (var slotReq in request.Slots)
    {
        var slot = new DoctorAvailability {
            DoctorId = doctorId,
            DayOfWeek = slotReq.DayOfWeek,
            StartTime = TimeOnly.Parse(slotReq.StartTime),
            EndTime = TimeOnly.Parse(slotReq.EndTime),
            IsActive = true
        };
        await uow.Availabilities.AddAsync(slot);
    }
    
    await uow.SaveChangesAsync();
  })
  → Transaction SQL : DELETE (soft) + INSERT en atomique

↓ Invalidation cache :
  - RemoveAsync("doctor:{doctorId}:detail")
  - RemoveByPrefixAsync("slots:doctor:{doctorId}:date:") // Tous les jours

↓ Retourne ScheduleDto avec les nouveaux slots

─── Réponse ────────────────────────────────────────────────────
← 200 OK
{ success: true, data: { slots: [...] }, message: "Planning mis à jour." }

─── Frontend ───────────────────────────────────────────────────
→ ScheduleManagementComponent reçoit la réponse
→ Affiche un toast "Planning mis à jour avec succès"
→ Met à jour l'affichage du planning
```

---

### 15.3 "L'admin approuve un médecin"

```
Client Angular : PATCH /api/v1/admin/doctors/{id}/verify
Authorization: Bearer eyJhb...  (role=Admin dans le JWT)
Body: { "approve": true, "note": null }

─── AdminController.VerifyDoctor() ────────────────────────────
↓ [Authorize(Roles = "Admin")] vérifié
↓ adminService.VerifyDoctorAsync(doctorId, request)

─── AdminService.VerifyDoctorAsync() ──────────────────────────
↓ Charge doctor + user depuis la base
↓ request.Approve = true :
    doctor.IsVerified = true
    doctor.VerifiedAt = DateTime.UtcNow
    doctor.RejectionNote = null
↓ uow.SaveChangesAsync()
  → UPDATE Doctors SET IsVerified=1, VerifiedAt='...' WHERE Id=...

↓ Notifie le médecin :
  notificationService.DispatchAsync(
    doctor.UserId,
    NotificationType.DoctorVerified,
    NotificationChannel.SMS,
    { DoctorName: "Dr. Ben Ali" }
  )
  → SMS envoyé via Twilio : "Dr. Ben Ali, votre profil a été approuvé !"

↓ Audit log :
  auditService.LogAsync(
    action: "VERIFY_DOCTOR",
    entityType: "Doctor",
    entityId: doctorId.ToString(),
    oldValue: { IsVerified: false },
    newValue: { IsVerified: true, VerifiedAt: "...", ApprovedBy: adminId }
  )
  → INSERT INTO AuditLogs (...) VALUES (...)

↓ Invalide le cache du médecin
  → cache.RemoveAsync("doctor:{id}:detail")
  → cache.RemoveByPrefixAsync("doctors:search:")

↓ Retourne PendingDoctorDto mis à jour

─── Réponse ────────────────────────────────────────────────────
← 200 OK : { success: true, data: { id, isVerified: true, verifiedAt: "..." } }

─── Côté médecin (en temps réel si connecté) ──────────────────
← SignalR WebSocket "NewNotification" → Badge cloche + 1
← SMS Twilio (asynchrone, ~2 secondes après la réponse)
```

---

### 15.4 "Le service NoShow détecte un absent"

```
─── Toutes les 15 minutes ─────────────────────────────────────

NoShowDetectionService.DetectNoShowsAsync()

↓ Requête SQL :
  SELECT a.*, p.*, d.*
  FROM Appointments a
  JOIN Patients p ON a.PatientId = p.UserId
  JOIN Doctors d ON a.DoctorId = d.Id
  WHERE a.Status = 1 (Confirmed)
    AND DATEADD(minute, 30, CAST(a.AppointmentDate as datetime) + CAST(a.StartTime as datetime))
        < GETUTCDATE()
    AND a.IsDeleted = 0

→ Suppose qu'un RDV était à 14h30, il est maintenant 15h05 (>30 min de grâce)

↓ Pour ce rendez-vous :
  appt.Status = AppointmentStatus.NoShow (4)
  uow.Appointments.Update(appt)

↓ Notification patient (fire-and-forget) :
  "Votre rendez-vous du 20/05 à 14:30 avec Dr. Ben Ali a été marqué non-présenté."

↓ Notification médecin (fire-and-forget) :
  "Le patient Ahmed Ben Salah ne s'est pas présenté le 20/05 à 14:30."

↓ uow.SaveChangesAsync()
  → UPDATE Appointments SET Status=4 WHERE Id=...

↓ Invalidation cache :
  cache.RemoveAsync("appointment:{id}")
  cache.RemoveByPrefixAsync("patient:{patientId}:appointments:")
  cache.RemoveByPrefixAsync("doctor:{doctorId}:appointments:")
```

---

*Backend DoctorConnect — Documentation générée à partir du code source (2026-05-09)*  
*ASP.NET Core 8 · EF Core 8 · SQL Server 2022 · Redis 7 · Clean Architecture*
