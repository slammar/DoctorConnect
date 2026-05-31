# DoctorConnect — Document de Référence Universelle

> **Version** : 2.0 · **Mis à jour** : 2026-05-09  
> **Usage** : Document AI-ready pour ChatGPT, Claude, Copilot, génération UML, onboarding développeurs

---

## 1. 📌 Vue d'ensemble du projet

### Nom
**DoctorConnect**

### Objectif principal
Plateforme de télémédecine tunisienne permettant aux **patients** de trouver, consulter et prendre rendez-vous avec des **médecins** en ligne ou en présentiel, avec suivi de dossiers médicaux, système d'avis, notifications multi-canal et panneau d'administration complet.

### Problématique résolue
- Difficulté à trouver un médecin disponible en Tunisie (filtrage par spécialité, ville, note, tarif)
- Gestion manuelle et fragmentée des rendez-vous médicaux
- Absence d'un espace numérique centralisé pour l'historique médical patient
- Manque de transparence sur les disponibilités des praticiens

### Type d'application
**Web Full-Stack SPA + API REST + SignalR temps réel**

### Stack technique

| Couche | Technologies |
|--------|-------------|
| **Backend** | ASP.NET Core 8 (C#), Entity Framework Core 8, SQL Server 2022 |
| **Cache** | Redis 7, ASP.NET 8 OutputCache |
| **Temps réel** | SignalR (ASP.NET Core) |
| **Authentification** | JWT HS256, Refresh Tokens, Bcrypt |
| **Notifications** | Twilio (SMS), SendGrid (Email), SignalR (In-App) |
| **Chiffrement** | AES-256 (historique médical patient) |
| **Frontend** | Angular 17, Bootstrap 5.3, Bootstrap Icons 1.11, RxJS 7.8 |
| **Calendrier** | FullCalendar 6 (Angular) |
| **Logging** | Serilog (Console + File JSON rolling) |
| **Tests** | xUnit + Moq + FluentAssertions (backend), Karma/Jasmine (frontend) |
| **Déploiement** | Docker / Docker Compose, Nginx (SPA), SQL Server 2022, Redis 7 |
| **Localisation** | fr-TN (Français), ar-TN (Arabe), devise TND |

---

## 2. 🧱 Architecture globale

### Pattern architectural
**Clean Architecture** — dépendances pointant de l'extérieur vers l'intérieur uniquement :

```
Domain → Application → Infrastructure → API
```

### Diagramme d'architecture (Mermaid)

```mermaid
graph TB
    subgraph "Client"
        FE["Angular 17 SPA<br/>(Bootstrap 5 + FullCalendar)"]
    end

    subgraph "API Layer - ASP.NET Core 8"
        CTRL["Controllers (20)"]
        MW["Middleware Pipeline<br/>(Auth, RateLimit, CORS, Logging)"]
        BG["Background Services<br/>(Reminders, NoShow, RetryNotif)"]
        HUB["SignalR Hub<br/>/hubs/notifications"]
        JWT["JwtService"]
    end

    subgraph "Application Layer"
        SVC["Services (23)<br/>(Auth, Appointment, Doctor,<br/>Patient, Review, Notification,<br/>Admin, Audit, Settings...)"]
        IFACES["Interfaces (23)"]
    end

    subgraph "Domain Layer"
        ENT["Entities (14)<br/>(User, Doctor, Patient,<br/>Appointment, Review,<br/>PatientDocument, AuditLog...)"]
        ENUMS["Enums (11)"]
        EXC["Domain Exceptions"]
        REPO_I["IRepository interfaces"]
    end

    subgraph "Infrastructure Layer"
        EF["EF Core DbContext<br/>(ApplicationDbContext)"]
        REPOS["Repositories (9)"]
        UOW["Unit of Work"]
        CACHE["CacheService (Redis)"]
        SMS["TwilioSmsService"]
        EMAIL["SendGridEmailService"]
        STORAGE["LocalStorageService"]
        HASHER["BcryptPasswordHasher"]
        SEEDER["DbSeeder"]
        PROTECT["DataProtectionService (AES-256)"]
        AUDIT["AuditService"]
        SIGNALR["HubContextSignalRNotifier"]
    end

    subgraph "Data Stores"
        SQL[("SQL Server 2022")]
        REDIS[("Redis 7")]
        FILES[("wwwroot/uploads")]
    end

    FE <-->|"HTTPS + JWT<br/>REST + SignalR"| CTRL
    CTRL --> MW
    CTRL --> SVC
    BG --> SVC
    HUB <-->|"WebSocket"| FE
    SVC --> IFACES
    SVC --> REPO_I
    SVC --> CACHE
    REPOS --> EF
    UOW --> REPOS
    EF --> SQL
    CACHE --> REDIS
    STORAGE --> FILES
    SMS -.->|"Twilio API"| PHONE["📱 Patient Phone"]
    EMAIL -.->|"SendGrid API"| EMAILBOX["📧 User Email"]
```

### Organisation des couches

| Projet | Rôle | Dépendances |
|--------|------|-------------|
| `DoctorConnect.Domain` | Entités, enums, interfaces de repo, exceptions métier | Aucune |
| `DoctorConnect.Application` | Services, DTOs, interfaces de service, mappings | Domain |
| `DoctorConnect.Infrastructure` | EF Core, repositories, cache, SMS, email, stockage, chiffrement, audit | Domain + Application |
| `DoctorConnect.API` | Controllers, middleware, JWT, DI, Background Services | Tous |

---

## 3. 📂 Structure du projet

```
D:\DoctorConnect\
├── DoctorConnect.sln                    # Solution Visual Studio (6 projets)
├── Directory.Build.props                # <NuGetAudit>false</NuGetAudit>
├── docker-compose.yml                   # Stack: sqlserver + redis + api + ui
├── docker-compose.override.yml
├── schema.sql                           # Dump du schéma DB
├── CLAUDE.md                            # Guide de développement (ce projet)
│
├── src/
│   ├── DoctorConnect.API/
│   │   ├── Auth/
│   │   │   ├── JwtService.cs            # Génération / validation JWT HS256
│   │   │   └── JwtSettings.cs           # POCO de config JWT
│   │   ├── BackgroundServices/
│   │   │   ├── AppointmentReminderService.cs   # Rappels SMS/Email 2h avant
│   │   │   ├── NoShowDetectionService.cs        # Marque NoShow auto post-heure
│   │   │   └── FailedNotificationRetryService.cs # Retry notifs échouées
│   │   ├── Controllers/                 # 20 controllers (voir §7)
│   │   ├── Extensions/
│   │   │   ├── ServiceCollectionExtensions.cs   # DI setup complet
│   │   │   └── MiddlewareExtensions.cs          # Enregistrement middlewares
│   │   ├── Hubs/
│   │   │   ├── NotificationHub.cs               # SignalR — push en temps réel
│   │   │   └── HubContextSignalRNotifier.cs     # Implémentation ISignalRNotifier
│   │   ├── Middleware/
│   │   │   ├── CorrelationIdMiddleware.cs
│   │   │   ├── ExceptionMiddleware.cs
│   │   │   ├── MaintenanceModeMiddleware.cs
│   │   │   ├── RequestLoggingMiddleware.cs
│   │   │   └── SecurityHeadersMiddleware.cs
│   │   ├── Swagger/                     # Filtres Swagger (enum, pagination, auth)
│   │   │   ├── AuthorizeCheckOperationFilter.cs
│   │   │   ├── EnumSchemaFilter.cs
│   │   │   ├── PaginationHeadersFilter.cs
│   │   │   ├── DefaultResponseFilter.cs
│   │   │   └── Examples/               # AppointmentExamples.cs, AuthExamples.cs
│   │   ├── Program.cs                   # Point d'entrée, pipeline middleware
│   │   ├── Program.Partial.cs
│   │   ├── appsettings.json
│   │   └── Dockerfile
│   │
│   ├── DoctorConnect.Application/
│   │   ├── DTOs/                        # 9 domaines de DTOs
│   │   │   ├── Auth/AuthDto.cs + AuthDtos.cs
│   │   │   ├── Appointments/AppointmentDto.cs
│   │   │   ├── Doctors/DoctorDto.cs
│   │   │   ├── Patients/PatientDto.cs
│   │   │   ├── Reviews/ReviewDto.cs
│   │   │   ├── Notifications/NotificationDto.cs
│   │   │   ├── Admin/AdminDto.cs + AdminStatsDto.cs
│   │   │   ├── Specialties/SpecialtyAdminDto.cs
│   │   │   └── Common/PagedResultDto.cs + UploadDto.cs + HomeStatsDto.cs
│   │   ├── Interfaces/                  # 23 contrats de service
│   │   ├── Mapping/
│   │   │   └── DoctorMappings.cs        # Extension methods: ToSummaryDto(), ToDetailDto()
│   │   └── Services/                    # 23 implémentations (voir §4.2)
│   │
│   ├── DoctorConnect.Domain/
│   │   ├── Entities/                    # 14 entités (+ BaseEntity)
│   │   ├── Enums/AppointmentStatus.cs   # 11 enums groupés
│   │   ├── Exceptions/                  # NotFoundException, ConflictException, etc.
│   │   └── Interfaces/                  # IRepository<T>, IUnitOfWork
│   │
│   └── DoctorConnect.Infrastructure/
│       ├── Data/
│       │   ├── ApplicationDbContext.cs  # DbContext principal
│       │   ├── ApplicationDbContextFactory.cs  # Factory pour migrations
│       │   ├── Configurations/          # 12 configs Fluent API
│       │   ├── Migrations/              # 8 migrations EF Core
│       │   └── DbSeeder.cs              # admin@doctorconnect.tn / Admin@123456
│       ├── Repositories/                # 9 repositories
│       ├── Caching/CacheService.cs      # Redis + fallback mémoire
│       ├── Auth/BcryptPasswordHasher.cs
│       ├── SMS/TwilioSmsService.cs
│       ├── Email/SendGridEmailService.cs
│       ├── Storage/LocalStorageService.cs
│       ├── Security/DataProtectionService.cs    # AES-256 chiffrement
│       ├── Audit/AuditService.cs                # Journalisation des actions
│       ├── Admin/
│       │   ├── AuditLogQueryService.cs
│       │   ├── AdminStatsService.cs
│       │   └── AdminUsersService.cs
│       └── Settings/SystemSettingsService.cs
│
├── tests/
│   ├── DoctorConnect.UnitTests/
│   │   ├── Services/                    # AuthServiceTests, AppointmentServiceTests, etc.
│   │   └── Validation/
│   └── DoctorConnect.IntegrationTests/
│       ├── Controllers/                 # AppointmentsControllerTests, AuthControllerTests
│       ├── Security/SecurityTests.cs
│       └── Fixtures/WebAppFactory.cs + JwtTestHelper.cs
│
└── frontend/                            # Angular 17 SPA
    ├── src/app/
    │   ├── app.routes.ts                # Routes principales (lazy-loaded)
    │   ├── core/
    │   │   ├── guards/                  # authGuard, roleGuard, guestGuard, doctorGuard, patientGuard
    │   │   ├── interceptors/            # auth, correlationId, error, loading
    │   │   ├── models/                  # 6 fichiers de modèles TypeScript
    │   │   ├── services/                # 13 services Angular
    │   │   └── utils/api.utils.ts       # unwrap<T>(), buildParams()
    │   ├── features/                    # 11 modules fonctionnels
    │   │   ├── admin/                   # Dashboard admin, users, audit, config, review moderation
    │   │   ├── auth/                    # Login, register, forgot/reset password
    │   │   ├── appointments/            # Liste, création, détail, vue médecin/patient
    │   │   ├── dashboard/               # Tableau de bord role-aware
    │   │   ├── doctors/                 # Annuaire, profil, calendrier, planning
    │   │   ├── patient/                 # Profil, antécédents, documents
    │   │   ├── reviews/                 # Formulaire d'avis
    │   │   ├── notifications/           # Centre de notifications
    │   │   ├── settings/                # Préférences notifications
    │   │   ├── home/                    # Landing page publique
    │   │   └── errors/                  # 404, 403, maintenance
    │   └── shared/
    │       ├── components/              # 12+ composants réutilisables
    │       ├── pipes/                   # AppointmentStatusPipe, ApiUrlPipe
    │       └── validators/              # DcValidators (custom Angular validators)
    ├── proxy.conf.json                  # /api/* → https://localhost:7001
    ├── angular.json
    └── Dockerfile                       # Multi-stage: Node builder + Nginx
```

---

## 4. ⚙️ Analyse du code

### 4.1 Entités Domain (C#)

#### `BaseEntity` — Classe de base abstraite
```csharp
public abstract class BaseEntity {
    public Guid     Id        { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool     IsDeleted { get; set; } = false;
    public string?  CreatedBy { get; set; }
    public string?  UpdatedBy { get; set; }
}
```
Toutes les entités héritent de `BaseEntity` sauf `AuditLog` et `SystemSetting`.

#### `User` — Compte utilisateur principal
```csharp
// Rôle défini par UserRole enum : Patient=0, Doctor=1, Admin=2, Staff=3
// Email nullable → les patients peuvent s'inscrire avec téléphone uniquement
// Index unique filtré sur Email (WHERE Email IS NOT NULL)
// RefreshTokenIssuedAt → plafond absolu de session (même avec refresh répété)
// NotificationPreferencesJson → JSON inline (évite une table pivot)
// PhoneVerificationCode / PhoneVerificationExpiry → OTP DB-persisted
// Address + City → géolocalisation approximative
string FullName => $"{FirstName} {LastName}";  // propriété calculée
```

#### `Doctor` — Profil médecin
```csharp
// FK: UserId → Users, SpecialtyId → Specialties
// LicenseNumber : UNIQUE (index filtré)
// IsVerified → false tant qu'admin n'a pas validé ; VerifiedAt horodaté
// RejectionNote → raison de rejet remplie par admin
// Rating decimal(3,2) → mis à jour asynchroniquement par ReviewService
// SubscriptionTier (Free/Basic/Premium/Enterprise) → contrôle les fonctionnalités
// ConsultationDurationMinutes : utilisé pour calculer EndTime des RDV
// ClinicAddress + Latitude/Longitude → géolocalisation clinique
```

#### `Appointment` — Rendez-vous médical
```csharp
// PatientId → Users (pas la table Patients — le patient est un User)
// AppointmentDate : DATE SQL (sans heure), StartTime/EndTime : TIME SQL
// Status : INT (0-5) — index filtré exclut Cancelled(2) et NoShow(4)
// RowVersion : SQL rowversion → concurrence optimiste anti-double-booking
// Fee nullable → certains RDV peuvent ne pas avoir de tarif fixé à la création
// IsVirtual + MeetingLink → consultation à distance
// ReminderSentAt → anti-doublon pour AppointmentReminderService
// CancellationReason → justification optionnelle à l'annulation
```

#### `Patient` — Profil médical du patient
```csharp
// Extension de User : informations médicales uniquement
// MedicalHistory : JSON sérialisé chiffré AES-256 (conditions, allergies, chirurgies)
// EmergencyContactName + EmergencyContactPhone → contact urgence
// InsuranceProvider + InsuranceNumber → assurance santé
// PreferredLanguage : French=0, Arabic=1
```

#### `Review` — Avis patient
```csharp
// Rating : 1-5 étoiles
// IsVerified → false par défaut (modération admin requise)
// IsReported → signalé par la communauté (flag → file de modération)
// ModerationNote → feedback admin sur le signalement
// AppointmentId → 1 seul avis par consultation (contrainte unique)
```

#### `Notification` — Notification système
```csharp
// Channel : SMS=0, Email=1, InApp=2, Push=3
// RetryCount : géré par FailedNotificationRetryService
// IsSent / SentAt → tracking de livraison
// IsRead / ReadAt → tracking de lecture (InApp uniquement)
// FailureReason → message d'erreur SMS/Email pour diagnostic
// AppointmentId nullable → lien contextuel optionnel
```

#### `PatientDocument` — Document médical patient
```csharp
// DoctorId nullable → patients peuvent uploader sans association médecin
// DocumentType enum : Prescription=0, LabResult=1, Radiology=2, Insurance=3, Other=4
// FileName + FileUrl → stockage local (wwwroot/uploads)
// AppointmentId nullable → document rattaché à une consultation optionnellement
// Validation : PDF, JPEG, PNG — taille max 10 MB
```

#### `DoctorAvailability` — Disponibilités hebdomadaires
```csharp
// DayOfWeek (enum système .NET : Sunday=0...Saturday=6)
// StartTime/EndTime : TimeOnly SQL
// IsActive → désactivation sans suppression
// Contrainte unicité : (DoctorId, DayOfWeek, StartTime)
```

#### `BlockedTime` — Plage horaire bloquée
```csharp
// StartUtc / EndUtc : stockés en UTC
// Type : Vacation=0, Conference=1, Emergency=2, Other=3
// Vérifiées lors de la génération de créneaux → créneau marqué isBlocked
```

#### `Specialty` — Spécialité médicale
```csharp
// Code : identifiant court unique (ex: "CARDIO", "DERMATO")
// NameFr + NameAr : bilinguisme français/arabe (marché tunisien)
// DisplayOrder : ordre d'affichage dans l'annuaire
// IsActive : désactivation sans suppression
```

#### `AuditLog` — Journal d'audit (N'hérite pas de BaseEntity — immuable)
```csharp
// Timestamp, UserId, UserEmail, UserRole → qui a fait l'action
// Action (string) → "CREATE", "UPDATE", "DELETE", "LOGIN", "VERIFY_DOCTOR"...
// EntityType + EntityId → quelle entité a été modifiée
// OldValue + NewValue → JSON sérialisé avant/après (diff)
// IpAddress + UserAgent → contexte réseau
// CorrelationId → liaison avec les logs de requête
// IsSuccess + ErrorMessage → résultat de l'action
```

#### `SystemSetting` — Paramètres système (N'hérite pas de BaseEntity)
```csharp
// Key : identifiant unique du paramètre (ex: "MaintenanceMode", "MaxAppointmentsPerDay")
// Value : string — sérialisé selon DataType
// Category : regroupement logique (ex: "General", "Email", "Scheduling")
// DataType : type de la valeur ("string", "int", "bool", "json")
// Description : documentation du paramètre pour l'UI admin
// UpdatedAt + UpdatedBy → traçabilité des changements
```

### 4.2 Services Application (C#)

| Interface | Implémentation | Rôle principal |
|-----------|----------------|----------------|
| `IAuthService` | `AuthService` | Register, Login, OTP, Refresh, Logout, ChangePassword |
| `IAppointmentService` | `AppointmentService` | CRUD RDV, Confirm, Cancel, Complete, Reschedule |
| `IDoctorService` | `DoctorService` | Recherche, profil, planning, créneaux, absences, templates, stats |
| `IPatientService` | `PatientService` | Profil, antécédents médicaux (chiffrés), documents |
| `IReviewService` | `ReviewService` | Création, modération admin, modération médecin, signalement |
| `INotificationService` | `NotificationService` | Multi-canal, préférences, SignalR push |
| `IAdminService` | `AdminService` | Vérification médecins, création compte docteur admin |
| `IAdminStatsService` | `AdminStatsService` | Dashboard stats, séries temporelles, stats spécialités |
| `IAdminUsersService` | `AdminUsersService` | Recherche, activation, désactivation, suppression, reset MDP |
| `IAuditLogQueryService` | `AuditLogQueryService` | Recherche logs, historique entité, export |
| `ISystemSettingsService` | `SystemSettingsService` | Lecture/écriture paramètres système groupés |
| `ISpecialtyService` | `SpecialtyService` | CRUD spécialités (admin), liste publique |
| `IUploadService` | `UploadService` | Upload avatar, suppression avatar |
| `IStorageService` | `LocalStorageService` | Persistance fichiers (avatars, documents) |
| `ICacheService` | `CacheService` | Redis/mémoire : Get, Set, Remove, RemoveByPrefix |
| `IPasswordHasher` | `BcryptPasswordHasher` | HashPassword (bcrypt coût 12), VerifyPassword |
| `IJwtService` | `JwtService` (API) | GenerateTokens, ValidateToken, RefreshToken |
| `IEmailService` | `SendGridEmailService` | Envoi emails transactionnels via SendGrid |
| `ISmsService` | `TwilioSmsService` | Envoi SMS OTP via Twilio |
| `IDataProtectionService` | `DataProtectionService` | EncryptAsync / DecryptAsync (AES-256) |
| `IAuditService` | `AuditService` | LogAsync → enregistre un AuditLog |
| `ISignalRNotifier` | `HubContextSignalRNotifier` | NotifyUserAsync, NotifyAppointmentUpdateAsync |
| `INotificationTemplateService` | `NotificationTemplateService` | GetTemplateAsync → texte localisé |

#### `AuthService` — Flux clés
Flux de création de compte médecin :
1. Validation unicité : email, téléphone, numéro de licence
2. Vérification existence spécialité
3. Transaction : création `User` + `Doctor` + `Patient` profile stub
4. Génération JWT + refresh token
5. Notification async aux admins (`NotifyDoctorRegisteredAsync`)

Gestion OTP (reset mot de passe) :
- Cache key : `auth:otp:{phone}` → TTL 30 min
- Cooldown : `auth:otp_cooldown:{phone}` → TTL 60s
- Tentatives : `auth:otp_attempts:{phone}` → max 5

#### `AppointmentService` — Flux de création de RDV
1. Date ≥ UtcNow + 30 min
2. Chargement patient + médecin
3. Vérification `IsAvailable` du médecin
4. Vérification créneau dans les disponibilités du médecin
5. Calcul `EndTime = StartTime + ConsultationDurationMinutes`
6. `HasConflictAsync` → détection double-booking
7. Vérification absences bloquées (`BlockedTime`)
8. Création + invalidation cache
9. Notifications patient et médecin

#### `NotificationService` — Multi-canal
- Sélection canal selon préférences utilisateur (JSON)
- Fallback sur préférences système si null
- Canal InApp → sauvegarde en DB + push SignalR
- Canal SMS → Twilio API
- Canal Email → SendGrid API

#### `AdminStatsService` — Agrégations
- `GetDashboardStatsAsync` → vue d'ensemble (utilisateurs, RDV, revenus, avis en attente)
- `GetAppointmentsOverTimeAsync` → agrégation daily/weekly/monthly
- `GetRevenueOverTimeAsync` → totaux par période
- `GetSpecialtyStatsAsync` → nb RDV + tarif moyen par spécialité
- Toutes les réponses mises en cache 10 min

### 4.3 Controllers API (C#)

Tous les controllers suivent ce pattern de réponse :
```csharp
return Ok(new ApiResponse<T> {
    Success = true,
    Data = result,
    Message = "...",
    TraceId = HttpContext.TraceIdentifier
});
```

Headers pagination ajoutés pour les endpoints paginés :
```
X-Total-Count: 42
X-Total-Pages: 3
X-Current-Page: 1
```

### 4.4 Services Angular (TypeScript)

#### `AuthService` — Gestion de session
```typescript
// Signals réactifs :
readonly currentUser = signal<UserInfo | null>(null);
readonly isAuthenticated = computed(() => currentUser() !== null);
readonly userRole = computed(() => currentUser()?.role ?? null);
readonly sessionReady$ // BehaviorSubject → true quand restore terminé
// Access token : mémoire uniquement (sécurité XSS)
// Refresh token : localStorage (clé dc_refresh_token)
// Refresh proactif 5 min avant expiration (setTimeout)
```

#### `TokenService`
- Décode le JWT avec `jwt-decode`
- Lit `payload.role`, `payload.is_active`, `payload.is_email_verified`
- `getTokenTtlSeconds()` → durée de vie restante

#### `TokenRefreshService`
- File d'attente des requêtes 401 pendant un seul refresh en vol
- Évite les appels parallèles multiples de refresh

#### `DoctorService`
```typescript
// Cache des spécialités au niveau service (shareReplay(1))
private readonly _specialties$ = this._http.get<...>('/specialties')
    .pipe(map(unwrap), shareReplay(1));
// Tous les composants partagent le même appel HTTP
```

#### `ThemeService`
```typescript
// Thème dark/light/auto via signal + CSS variables Bootstrap
// Anti-FOUC : classe appliquée avant le premier rendu Angular
// Préférence persistée en localStorage (clé 'dc-theme')
```

#### `api.utils.ts` — Utilitaires partagés
```typescript
function unwrap<T>(res: ApiResponse<T>): T  // extrait data ou throw
function buildParams(query: object): HttpParams  // ignore undefined/null/''
```

---

## 5. 🔄 Flux de fonctionnement

### 5.1 Workflow global — Prise de rendez-vous (Patient)

```mermaid
sequenceDiagram
    actor P as Patient
    participant FE as Angular SPA
    participant API as ASP.NET Core API
    participant DB as SQL Server
    participant REDIS as Redis
    participant NOTIF as Notifications

    P->>FE: 1. Recherche médecin (nom/spécialité/ville)
    FE->>API: GET /api/v1/doctors?specialtyId=X&city=Y
    API->>REDIS: Check cache "doctors:search:..."
    REDIS-->>API: Miss
    API->>DB: DoctorRepository.SearchAsync(filters)
    DB-->>API: List<DoctorSummaryDto>
    API-->>FE: 200 + doctors[]

    P->>FE: 2. Sélectionne médecin + date
    FE->>API: GET /api/v1/doctors/{id}/slots?date=2026-04-30
    API->>DB: AvailabilityRepository + BlockedTimes
    DB-->>API: List<TimeSlot>
    API-->>FE: 200 + slots[]

    P->>FE: 3. Confirme RDV
    FE->>API: POST /api/v1/appointments
    API->>DB: HasConflictAsync() — vérifie double-booking
    API->>DB: INSERT Appointment (Status=Pending)
    API->>NOTIF: NotifyAsync(patient + doctor)
    NOTIF->>DB: INSERT Notification (InApp)
    NOTIF-->>P: 📱 SMS Twilio
    NOTIF-->>P: 📧 Email SendGrid
    API-->>FE: 201 + AppointmentDetailDto

    P-->>FE: 4. Voit confirmation tableau de bord
```

### 5.2 Workflow — Authentification et refresh token

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant FE as Angular
    participant INT as auth.interceptor
    participant API as API

    U->>FE: Login (email + password)
    FE->>API: POST /auth/login
    API-->>FE: { accessToken (15min), refreshToken (7j) }
    FE->>FE: AccessToken → mémoire (signal)\nRefreshToken → localStorage

    Note over FE: 10 min plus tard...
    FE->>API: GET /appointments (accessToken presque expiré)
    API-->>FE: 401 Unauthorized
    INT->>INT: Met request en file d'attente
    INT->>API: POST /auth/refresh-token
    API-->>INT: Nouveau pair de tokens
    INT->>INT: Retry toutes les requêtes en attente
    INT-->>FE: Response originale
```

### 5.3 Cycle de vie d'un rendez-vous

```mermaid
stateDiagram-v2
    [*] --> Pending : POST /appointments (patient)
    Pending --> Confirmed : PATCH /confirm (médecin)
    Pending --> Cancelled : POST /cancel (patient ou médecin)
    Confirmed --> Completed : PATCH /complete (médecin)
    Confirmed --> Cancelled : POST /cancel
    Confirmed --> NoShow : [auto via NoShowDetectionService]
    Confirmed --> Rescheduled : POST /reschedule
    Rescheduled --> Pending : Nouveau RDV créé
    Completed --> [*]
    Cancelled --> [*]
    NoShow --> [*]
```

### 5.4 Pipeline middleware (ordre critique)

```
Request →
  1. ResponseCompression   (wrap tout, même les erreurs)
  2. CorrelationId         (X-Correlation-ID sur tous les logs)
  3. Swagger [dev only]
  4. SecurityHeaders       (HSTS, CSP, X-Frame-Options)
  5. MaintenanceMode       (503 si activé dans SystemSettings)
  6. ExceptionHandling     (catch → ProblemDetails RFC 7807)
  7. RequestLogging        (méthode, path, status, durée)
  8. HttpsRedirection
  9. CORS                  (avant Auth — preflight anonymous)
  10. RateLimiter          (global 100 req/10s, auth 5 req/min)
  11. OutputCache          (10s base policy)
  12. Authentication
  13. Authorization
  14. Controllers / SignalR Hub / HealthChecks
← Response
```

---

## 6. 🧠 Logique métier

### 6.1 Règles de planification
- RDV doit être planifié **au moins 30 minutes dans le futur**
- Le créneau doit tomber dans les **disponibilités hebdomadaires** du médecin (`DoctorAvailability`)
- Le créneau ne doit pas chevaucher une **plage bloquée** (`BlockedTime` — vacances, conférence, urgence)
- **Anti-double-booking** : `HasConflictAsync()` + `RowVersion` (concurrence optimiste)
- Index filtré SQL exclut `Cancelled` et `NoShow` des vérifications de conflits
- Durée de créneau = `Doctor.ConsultationDurationMinutes` (configurable, défaut 30 min)

### 6.2 Règles de génération de créneaux
- `GET /doctors/{id}/slots?date=X` : génère créneaux sur la journée demandée
- `GET /doctors/{id}/slots/range?from=X&to=Y` : jusqu'à 30 jours maximum
- Chaque créneau retourné contient `isBooked`, `isBlocked`, `isPast`
- Template de planning (`ScheduleTemplate`) : application en un click de disponibilités prédéfinies

### 6.3 Règles de vérification médecin
- Nouveau médecin : `IsVerified = false` jusqu'à validation admin
- Admin peut **approuver** (`IsVerified = true`, `VerifiedAt` horodaté) ou **rejeter** (`RejectionNote` renseignée)
- Médecin non vérifié : visible dans l'annuaire mais ne peut pas recevoir de RDV

### 6.4 Règles d'évaluation
- 1 seul avis par consultation terminée (unique constraint sur `AppointmentId`)
- Avis doivent être vérifiés par admin avant publication (`IsVerified`)
- Rating agrégé `Doctor.Rating` mis à jour à chaque approbation d'avis
- Signalement possible → `IsReported = true` → file de modération admin
- Médecin peut modérer ses propres avis (`POST /reviews/{id}/doctor-moderate`)

### 6.5 Règles de session
- Access token : 15 minutes (mémoire only)
- Refresh token : 7 jours (localStorage, rotation à chaque refresh)
- `RefreshTokenIssuedAt` : timestamp de première connexion → plafond absolu
- Logout : révocation server-side du refresh token

### 6.6 Règles de sécurité des données
- Historique médical patient chiffré AES-256 en base de données
- Documents médicaux stockés sous GUID (pas de nom utilisateur dans le chemin)
- Formats acceptés pour documents : PDF, JPEG, PNG — taille max 10 MB
- Formats acceptés pour avatar : JPEG, PNG, WebP — taille max 5 MB

### 6.7 Cas d'utilisation principaux

| Acteur | Cas d'utilisation |
|--------|------------------|
| **Patient** | S'inscrire (email ou téléphone), chercher médecin, prendre RDV (présentiel/virtuel), voir historique médical, uploader documents, laisser avis, réinitialiser mot de passe via SMS OTP |
| **Médecin** | S'inscrire (email obligatoire + licence), configurer disponibilités, gérer RDV (confirmer/terminer), voir calendrier, accéder statistiques, configurer durée consultation, bloquer des plages, modérer ses avis |
| **Admin** | Vérifier médecins, gérer utilisateurs, modérer avis, voir logs d'audit, configurer paramètres système, exporter rapports CSV, voir dashboard stats, gérer spécialités |
| **Staff** | Sous-ensemble admin (modération + users, pas les configs système) |

---

## 7. 🔗 API et intégrations

### 7.1 Base URL
```
Development : https://localhost:26917/api/v1
Production  : https://api.doctorconnect.tn/api/v1
```

### 7.2 Endpoints complets

#### Authentification (`/auth`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| POST | `/auth/login` | Public | Login (email ou téléphone tunisien) |
| POST | `/auth/register/patient` | Public | Inscription patient |
| POST | `/auth/register/doctor` | Public | Inscription médecin (en attente vérification) |
| POST | `/auth/register` | Public | Inscription générique (legacy) |
| POST | `/auth/refresh-token` | Public | Renouveler pair de tokens |
| POST | `/auth/logout` | Auth | Révocation refresh token |
| POST | `/auth/forgot-password` | Public | Envoyer OTP SMS |
| POST | `/auth/reset-password` | Public | Réinitialiser avec OTP |
| POST | `/auth/send-verification` | Auth | Envoyer OTP vérification téléphone |
| POST | `/auth/verify-phone` | Auth | Vérifier téléphone avec OTP |
| POST | `/auth/change-password` | Auth | Changer mot de passe |
| GET | `/auth/verify-email` | Public | Vérification email via token |

#### Médecins (`/doctors`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/doctors` | Public | Recherche paginée (spécialité, ville, note, date, distance) |
| GET | `/doctors/{id}` | Public | Profil complet avec disponibilités |
| GET | `/doctors/me` | Doctor | Mon profil |
| PUT | `/doctors/{id}` | Doctor | Mise à jour profil |
| DELETE | `/doctors/{id}` | Admin | Suppression soft d'un médecin |
| POST | `/doctors` | Admin | Création compte médecin par admin |
| GET | `/doctors/{id}/statistics` | Doctor | Statistiques personnelles (RDV, revenus) |
| GET | `/doctors/{id}/schedule` | Auth | Disponibilités hebdomadaires |
| PUT | `/doctors/{id}/schedule` | Doctor | Remplacer tout le planning hebdomadaire |
| POST | `/doctors/{id}/schedule/slots` | Doctor | Ajouter un créneau de disponibilité |
| PUT | `/doctors/{id}/schedule/slots/{slotId}` | Doctor | Modifier un créneau |
| DELETE | `/doctors/{id}/schedule/slots/{slotId}` | Doctor | Supprimer un créneau |
| PATCH | `/doctors/{id}/schedule/slots/{slotId}/toggle` | Doctor | Activer/désactiver un créneau |
| POST | `/doctors/{id}/schedule/template` | Doctor | Appliquer un template de planning prédéfini |
| GET | `/doctors/{id}/slots` | Public | Créneaux disponibles pour une date |
| GET | `/doctors/{id}/slots/range` | Public | Créneaux disponibles sur une plage (max 30j) |
| GET | `/doctors/{id}/blocked-times` | Auth | Lister les plages bloquées |
| POST | `/doctors/{id}/blocked-times` | Doctor | Ajouter une plage bloquée |
| DELETE | `/doctors/{id}/blocked-times/{btId}` | Doctor | Supprimer une plage bloquée |
| GET | `/doctors/{id}/appointments` | Doctor | RDV du médecin (paginé) |

#### Rendez-vous (`/appointments`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/appointments/my` | Auth | Mes rendez-vous (paginé) |
| POST | `/appointments` | Patient | Créer RDV |
| GET | `/appointments/{id}` | Auth | Détail RDV |
| PUT | `/appointments/{id}` | Auth | Modifier RDV (Pending/Confirmed seulement) |
| PATCH | `/appointments/{id}/confirm` | Doctor | Confirmer RDV |
| PATCH | `/appointments/{id}/cancel` | Auth | Annuler RDV (2h de préavis minimum) |
| PATCH | `/appointments/{id}/complete` | Doctor | Marquer terminé |
| POST | `/appointments/{id}/reschedule` | Auth | Replanifier |
| GET | `/appointments/patient/{patientId}` | Auth | RDV d'un patient (paginé) |
| GET | `/appointments/doctor/{doctorId}` | Auth | RDV d'un médecin (paginé) |
| GET | `/appointments/doctor/{doctorId}/schedule` | Auth | Planning journalier du médecin |

#### Patients (`/patients`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/patients/me` | Patient | Mon profil |
| PUT | `/patients/me` | Patient | MAJ mon profil |
| GET | `/patients/{id}` | Auth | Profil patient par ID |
| PUT | `/patients/{id}` | Auth | MAJ profil patient |
| GET | `/patients/me/medical-history` | Patient | Antécédents médicaux (déchiffrés) |
| PUT | `/patients/me/medical-history` | Patient | MAJ antécédents (chiffrés AES-256) |
| GET | `/patients/{id}/appointments` | Auth | RDV du patient (paginé) |
| GET | `/patients/{id}/documents` | Auth | Documents médicaux |
| POST | `/patients/{id}/documents` | Patient | Upload document (PDF/JPEG/PNG, max 10MB) |
| DELETE | `/patients/{id}/documents/{docId}` | Patient | Supprimer document |

#### Avis (`/reviews`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| POST | `/reviews` | Patient | Créer avis (après consultation terminée) |
| GET | `/reviews/doctor/{doctorId}` | Public | Avis vérifiés d'un médecin (paginé) |
| PUT | `/reviews/{id}` | Patient | Modifier avis |
| DELETE | `/reviews/{id}` | Patient/Admin | Supprimer avis |
| GET | `/reviews/my-pending` | Doctor | Avis en attente de modération (vue médecin) |
| POST | `/reviews/{id}/doctor-moderate` | Doctor | Médecin accepte ou demande suppression |

#### Notifications (`/notifications`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/notifications` | Auth | Liste paginée (header X-Unread-Count) |
| PUT | `/notifications/{id}/read` | Auth | Marquer lue |
| PUT | `/notifications/read-all` | Auth | Marquer toutes lues |
| GET | `/notifications/preferences` | Auth | Préférences de notification |
| PUT | `/notifications/preferences` | Auth | Sauvegarder préférences |
| POST | `/notifications/send` | Admin | Envoyer notification à un utilisateur |

#### Uploads (`/uploads`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| POST | `/uploads/avatar` | Auth | Upload photo de profil (JPEG/PNG/WebP, max 5MB) |
| DELETE | `/uploads/avatar` | Auth | Supprimer photo de profil |

#### Spécialités (`/specialties`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/specialties` | Public | Liste des spécialités actives (cache 30 min) |

#### Page d'accueil (`/home`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/home/stats` | Public | Statistiques landing page (cache 10 min) |

#### Santé (`/health`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/health` | Public | Status API + DB + Redis |

#### Administration — Médecins (`/admin`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/admin/doctors/pending` | Admin | Médecins en attente (paginé) |
| PATCH | `/admin/doctors/{id}/verify` | Admin | Approuver/Rejeter médecin |

#### Administration — Utilisateurs (`/admin/users`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/admin/users` | Admin | Recherche utilisateurs (paginé) |
| GET | `/admin/users/{id}` | Admin | Détail utilisateur |
| PATCH | `/admin/users/{id}/activate` | Admin | Activer compte |
| PATCH | `/admin/users/{id}/deactivate` | Admin | Désactiver compte (avec raison) |
| DELETE | `/admin/users/{id}` | Admin | Suppression soft + anonymisation PII |
| POST | `/admin/users/{id}/reset-password` | Admin | Reset MDP temporaire |

#### Administration — Avis (`/admin/reviews`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/admin/reviews/pending` | Admin | Avis à modérer (paginé) |
| PATCH | `/admin/reviews/{id}/moderate` | Admin | Approuver/Rejeter avis |

#### Administration — Audit (`/admin/audit-logs`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/admin/audit-logs` | Admin | Recherche logs d'audit (filtres multiples, paginé) |
| GET | `/admin/audit-logs/{id}` | Admin | Détail d'un log |
| GET | `/admin/audit-logs/entity/{entityType}/{entityId}` | Admin | Historique complet d'une entité |

#### Administration — Statistiques (`/admin/stats`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/admin/stats` | Admin | Dashboard stats (cache 10 min) |
| GET | `/admin/stats/appointments` | Admin | Nb RDV dans le temps (daily/weekly/monthly) |
| GET | `/admin/stats/revenue` | Admin | Revenus dans le temps |
| GET | `/admin/stats/specialties` | Admin | Stats par spécialité |

#### Administration — Configuration (`/admin/config`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/admin/config` | Admin | Tous les paramètres groupés par catégorie |
| GET | `/admin/config/{key}` | Admin | Valeur brute d'un paramètre |
| PUT | `/admin/config` | Admin | MAJ bulk des paramètres |

#### Administration — Spécialités (`/admin/specialties`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/admin/specialties` | Admin | Liste avec compteurs médecins (paginé) |
| GET | `/admin/specialties/{id}` | Admin | Détail spécialité |
| POST | `/admin/specialties` | Admin | Créer spécialité |
| PUT | `/admin/specialties/{id}` | Admin | Modifier spécialité |
| PATCH | `/admin/specialties/{id}/toggle-active` | Admin | Activer/Désactiver spécialité |
| DELETE | `/admin/specialties/{id}` | Admin | Suppression soft |

#### Administration — Rapports (`/admin/reports`)
| Méthode | Endpoint | Auth | Description |
|---------|----------|------|-------------|
| GET | `/admin/reports/appointments/csv` | Admin | Export CSV rendez-vous |
| GET | `/admin/reports/users/csv` | Admin | Export CSV utilisateurs |

### 7.3 Format de réponse universel
```json
{
  "success": true,
  "data": { ... },
  "message": "Operation successful",
  "traceId": "00-abc123-def456-00"
}
```

Erreur :
```json
{
  "success": false,
  "data": null,
  "message": "Ce créneau vient d'être réservé par un autre patient.",
  "traceId": "00-abc123-def456-00"
}
```

### 7.4 Services externes
| Service | Usage | SDK |
|---------|-------|-----|
| **Twilio** | SMS OTP, rappels RDV | Twilio C# SDK |
| **SendGrid** | Emails transactionnels | SendGrid C# SDK |
| **SignalR** | Notifications temps réel | Microsoft.AspNetCore.SignalR |
| **SQL Server 2022** | Stockage principal | EF Core 8 |
| **Redis 7** | Cache distribué | StackExchange.Redis |

---

## 8. 🔢 Enums (valeurs complètes)

| Enum | Valeurs |
|------|---------|
| `UserRole` | Patient=0, Doctor=1, Admin=2, Staff=3 |
| `AppointmentStatus` | Pending=0, Confirmed=1, Cancelled=2, Completed=3, NoShow=4, Rescheduled=5 |
| `SubscriptionTier` | Free=0, Basic=1, Premium=2, Enterprise=3 |
| `Gender` | Male=0, Female=1 |
| `NotificationType` | AppointmentCreated=0, AppointmentReminder=1, AppointmentCancelled=2, AppointmentRescheduled=3, AppointmentCompleted=4, AppointmentConfirmed=5, DoctorPendingVerification=6 |
| `NotificationChannel` | SMS=0, Email=1, InApp=2, Push=3 |
| `BlockType` | Vacation=0, Conference=1, Emergency=2, Other=3 |
| `DocumentType` | Prescription=0, LabResult=1, Radiology=2, Insurance=3, Other=4 |
| `Language` | French=0, Arabic=1 |
| `DoctorSortBy` | Rating=0, Distance=1 (nécessite lat/lon), Fee=2 |
| `ScheduleTemplate` | StandardWorkweek=0, SplitShift=1, WeekendClinic=2, MorningOnly=3, EveningOnly=4 |

---

## 9. 🧪 Tests et qualité

### 9.1 Tests unitaires (xUnit + Moq + FluentAssertions)
```
DoctorConnect.UnitTests/
├── Services/
│   ├── AuthServiceTests.cs          # Register, Login, OTP, Token refresh
│   ├── AppointmentServiceTests.cs   # Create, Cancel, Conflict detection
│   ├── DoctorServiceTests.cs        # Search, Schedule, Availability
│   └── NotificationServiceTests.cs  # Canal routing, retry logic
└── Validation/
    └── AppointmentDtoValidationTests.cs
```

Commande :
```bash
dotnet test tests/DoctorConnect.UnitTests/ --filter "FullyQualifiedName~AuthServiceTests"
```

### 9.2 Tests d'intégration
```
DoctorConnect.IntegrationTests/
├── Controllers/
│   ├── AppointmentsControllerTests.cs   # End-to-end HTTP sur WebApplicationFactory
│   └── AuthControllerTests.cs
├── Security/SecurityTests.cs            # Rate limiting, headers, auth flows
└── Fixtures/
    ├── WebAppFactory.cs                 # In-memory DB séparée par test
    └── JwtTestHelper.cs                 # Génération tokens de test
```

### 9.3 Points d'attention qualité

**Points solides :**
- Concurrence optimiste via `RowVersion` sur `Appointment`
- Soft deletes globaux via EF query filters
- `NoTrackingWithIdentityResolution` par défaut (performance)
- Transactions via `IUnitOfWork.ExecuteInTransactionAsync()`
- Retry automatique des notifications échouées
- Chiffrement AES-256 des données médicales sensibles
- Audit trail complet sur les actions sensibles

**Points d'attention :**
- Les notifications SMS/Email sont fire-and-forget dans certains contextes → surveiller les logs d'erreur
- `MedicalHistory` stocké en JSON chiffré dans `Patient` → difficile à requêter finement
- `NotificationPreferencesJson` inline → migration future vers table dédiée si les préférences s'enrichissent
- Stockage fichiers local (`wwwroot/uploads`) → non scalable multi-instance

---

## 10. 📈 Scalabilité et performance

### 10.1 Optimisations existantes
- **Redis** : cache distribué pour recherche médecins, slots, profils, spécialités, stats admin
- **OutputCache** : 10s de cache HTTP natif ASP.NET 8 (30 min pour spécialités, 10 min pour stats)
- **NoTrackingWithIdentityResolution** : requêtes en lecture sans overhead de tracking
- **shareReplay(1)** au niveau service Angular : un seul appel HTTP pour les spécialités partagées entre composants
- **Lazy loading** Angular : chaque feature module chargé à la demande
- **OnPush change detection** : re-rendus minimaux sur tous les composants
- **Signals Angular 17** : réactivité fine-grained sans Zone.js polling
- **Sequential GUIDs** (`NEWSEQUENTIALID()`) : fragmentation d'index réduite
- **Index filtré** appointments : exclut Cancelled/NoShow des vérifications de conflits

### 10.2 Limites actuelles
| Limite | Impact | Solution suggérée |
|--------|--------|-------------------|
| Fichiers uploadés en local (`wwwroot/uploads`) | Non scalable multi-instance | Azure Blob Storage / S3 |
| Recherche médecins : texte libre uniquement | Pas de recherche floue | Elasticsearch / Azure Cognitive Search |
| Distance calculée côté SQL (Haversine) | N+1 potentiel | Index spatial SQL Server geography |
| SMS/Email synchrones dans le flux RDV | Latence ajoutée | Queue (RabbitMQ / Azure Service Bus) |
| Pas de pagination infinie frontend | UX limitée sur gros volumes | IntersectionObserver + cursor pagination |

### 10.3 Recommandations de montée en charge
1. Activer **Azure Application Insights** (commenté dans Program.cs)
2. Migrer le stockage fichiers vers **Azure Blob Storage**
3. Ajouter une **message queue** pour les notifications asynchrones
4. Implémenter **read replicas** SQL Server pour les requêtes d'analytics admin
5. Activer **CDN** pour les assets statiques Angular

---

## 11. 🔐 Sécurité

### 11.1 Authentification et autorisation
- **JWT HS256** avec clé secrète ≥ 32 caractères
- Access token **15 minutes** (mémoire uniquement côté frontend — protection XSS)
- Refresh token **7 jours** avec rotation à chaque renouvellement
- Claim `role` (court nom) stocké dans le token — validé via `RoleClaimType = "role"`
- Guards Angular attendent `sessionReady$` avant évaluation (évite la race condition au démarrage)

### 11.2 Protection des données
- **Bcrypt** (coût 12) — pas de stockage en clair pour les mots de passe
- Reset via **OTP SMS** (6 chiffres, 30 min TTL, 60s cooldown, 5 tentatives max)
- **AES-256** : historique médical patient chiffré en base de données
- **Anonymisation PII** lors de la suppression d'un utilisateur par admin

### 11.3 Rate limiting
- Global : **100 req / 10 secondes** (sliding window)
- Auth endpoints : **5 req / minute** (fixed window)
- Tests d'intégration : désactivé via `Testing:DisableRateLimiting`

### 11.4 En-têtes de sécurité (SecurityHeadersMiddleware)
```
Strict-Transport-Security: max-age=31536000; includeSubDomains
Content-Security-Policy: default-src 'self'; ...
X-Frame-Options: DENY
X-Content-Type-Options: nosniff
X-XSS-Protection: 1; mode=block
Referrer-Policy: strict-origin-when-cross-origin
```

### 11.5 Vulnérabilités mitigées
| Risque | Mitigation |
|--------|-----------|
| **XSS** | Access token en mémoire (pas localStorage), CSP headers |
| **CSRF** | Tokens Bearer (pas cookies), CORS strict |
| **SQL Injection** | EF Core paramétré uniquement |
| **Double-booking** | `HasConflictAsync` + `RowVersion` optimistic concurrency |
| **Énumération utilisateurs** | Messages d'erreur génériques sur OTP/login |
| **Brute force** | Rate limiting + lockout OTP (5 tentatives) |
| **IDOR** | Vérifications de propriété dans les services (patientUserId == requester) |
| **Path Traversal** | Uploads via GUID → pas de nom utilisateur dans le chemin |
| **Data Breach médical** | AES-256 sur MedicalHistory avant persistance |

### 11.6 Points d'amélioration
- Ajouter **refresh token binding** (IP ou User-Agent) pour détecter le vol de token
- Implémenter **compte verrouillé** après N tentatives de login échouées
- Ajouter **audit de connexion** (IP, date) visible par l'utilisateur
- Rotation des **clés JWT** sans downtime (JWKS endpoint)

---

## 12. 🧩 Diagrammes UML (Mermaid)

### 12.1 Diagramme de classes — Domaine

```mermaid
classDiagram
    class BaseEntity {
        +Guid Id
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +bool IsDeleted
        +string? CreatedBy
        +string? UpdatedBy
    }

    class User {
        +string FirstName
        +string LastName
        +string? Email
        +string PasswordHash
        +string? PhoneNumber
        +Gender Gender
        +DateTime? DateOfBirth
        +UserRole Role
        +bool IsEmailVerified
        +bool IsActive
        +string? RefreshToken
        +DateTime? RefreshTokenIssuedAt
        +string? ProfilePictureUrl
        +string? Address
        +string? City
        +string? NotificationPreferencesJson
        +string FullName
    }

    class Doctor {
        +Guid UserId
        +Guid SpecialtyId
        +string LicenseNumber
        +string? Biography
        +int YearsOfExperience
        +decimal ConsultationFee
        +string? ClinicName
        +string? ClinicAddress
        +string? City
        +double? Latitude
        +double? Longitude
        +int ConsultationDurationMinutes
        +bool IsAvailable
        +bool IsVerified
        +DateTime? VerifiedAt
        +string? RejectionNote
        +decimal Rating
        +int TotalReviews
        +SubscriptionTier SubscriptionTier
    }

    class Patient {
        +Guid UserId
        +string? BloodType
        +string? Allergies
        +string? ChronicConditions
        +string? EmergencyContactName
        +string? EmergencyContactPhone
        +string? InsuranceProvider
        +string? InsuranceNumber
        +Language PreferredLanguage
        +string? MedicalHistory
    }

    class Appointment {
        +Guid PatientId
        +Guid DoctorId
        +DateOnly AppointmentDate
        +TimeOnly StartTime
        +TimeOnly EndTime
        +AppointmentStatus Status
        +string? ReasonForVisit
        +string? Notes
        +string? CancellationReason
        +bool IsFirstVisit
        +bool IsVirtual
        +string? MeetingLink
        +decimal? Fee
        +bool IsPaid
        +DateTime? ReminderSentAt
        +byte[] RowVersion
    }

    class Specialty {
        +string Code
        +string NameFr
        +string NameAr
        +string? IconUrl
        +bool IsActive
        +int DisplayOrder
    }

    class DoctorAvailability {
        +Guid DoctorId
        +DayOfWeek DayOfWeek
        +TimeOnly StartTime
        +TimeOnly EndTime
        +bool IsActive
    }

    class BlockedTime {
        +Guid DoctorId
        +DateTime StartUtc
        +DateTime EndUtc
        +string? Reason
        +BlockType Type
    }

    class Review {
        +Guid DoctorId
        +Guid PatientId
        +Guid AppointmentId
        +int Rating
        +string? Comment
        +bool IsVerified
        +bool IsReported
        +string? ModerationNote
    }

    class Notification {
        +Guid UserId
        +Guid? AppointmentId
        +NotificationType Type
        +NotificationChannel Channel
        +string Message
        +bool IsSent
        +bool IsRead
        +int RetryCount
        +string? FailureReason
    }

    class PatientDocument {
        +Guid PatientId
        +Guid? DoctorId
        +Guid? AppointmentId
        +DocumentType DocumentType
        +string FileName
        +string FileUrl
        +string? Description
    }

    class AuditLog {
        +Guid Id
        +DateTime Timestamp
        +Guid? UserId
        +string UserEmail
        +string UserRole
        +string Action
        +string EntityType
        +string EntityId
        +string? OldValue
        +string? NewValue
        +string? IpAddress
        +string? UserAgent
        +string? CorrelationId
        +bool IsSuccess
        +string? ErrorMessage
    }

    class SystemSetting {
        +Guid Id
        +string Key
        +string Value
        +string Category
        +string DataType
        +string? Description
        +DateTime? UpdatedAt
        +string? UpdatedBy
    }

    BaseEntity <|-- User
    BaseEntity <|-- Doctor
    BaseEntity <|-- Patient
    BaseEntity <|-- Appointment
    BaseEntity <|-- Specialty
    BaseEntity <|-- DoctorAvailability
    BaseEntity <|-- BlockedTime
    BaseEntity <|-- Review
    BaseEntity <|-- Notification
    BaseEntity <|-- PatientDocument

    User "1" --> "0..1" Doctor : has
    User "1" --> "0..1" Patient : has
    Doctor "1" --> "*" Appointment : receives
    Doctor "1" --> "*" DoctorAvailability : has
    Doctor "1" --> "*" BlockedTime : has
    Doctor "1" --> "*" Review : receives
    Doctor "*" --> "1" Specialty : belongs to
    User "1" --> "*" Notification : receives
    Patient "1" --> "*" PatientDocument : owns
    Appointment "1" --> "0..1" Review : generates
```

### 12.2 Diagramme de séquence — Création de rendez-vous

```mermaid
sequenceDiagram
    participant C as Patient (Angular)
    participant I as auth.interceptor
    participant A as AppointmentsController
    participant S as AppointmentService
    participant R as IUnitOfWork
    participant DB as SQL Server
    participant NS as NotificationService
    participant SR as SignalR Hub

    C->>I: POST /appointments {doctorId, scheduledAt, ...}
    I->>I: Ajoute Authorization: Bearer <token>
    I->>A: Requête authentifiée
    A->>S: CreateAsync(patientUserId, request)
    S->>S: Vérifie scheduledAt > UtcNow + 30min
    S->>R: Patients.FirstOrDefault(UserId == patientUserId)
    R->>DB: SELECT Patient WHERE UserId = @id
    DB-->>R: Patient
    S->>R: Doctors.GetWithUser(doctorId)
    R->>DB: SELECT Doctor + Availabilities + BlockedTimes
    DB-->>R: Doctor
    S->>S: Vérifie IsAvailable + créneau dans disponibilités
    S->>S: Vérifie absence de BlockedTime sur le créneau
    S->>R: Appointments.HasConflictAsync(doctorId, start, end)
    R->>DB: SELECT COUNT(*) WHERE overlap AND Status NOT IN (2,4)
    DB-->>R: 0 (pas de conflit)
    S->>R: Appointments.AddAsync(newAppointment)
    S->>R: SaveChangesAsync() → SetAuditFields()
    R->>DB: INSERT Appointment (Status=Pending)
    DB-->>R: OK
    S->>NS: NotifyAsync(patient, AppointmentCreated)
    NS->>DB: INSERT Notification (InApp)
    NS->>SR: SendAsync(patientUserId, notification)
    SR-->>C: 📲 Push temps réel
    NS-->>S: OK (SMS/Email async)
    S-->>A: AppointmentDetailDto
    A-->>C: 201 Created + {success:true, data:{...}}
```

### 12.3 Diagramme de composants — Frontend Angular

```mermaid
graph TB
    subgraph "App Shell"
        AS["AppShellComponent\n(sidebar + topbar)"]
        NB["NotificationBellComponent\n(badge + dropdown)"]
    end

    subgraph "Core Services"
        AUTH["AuthService\n(signals: currentUser, isAuthenticated)"]
        TOKEN["TokenService\n(JWT decode)"]
        REFRESH["TokenRefreshService\n(401 queue)"]
        APPT_S["AppointmentService"]
        DOC_S["DoctorService\n(shareReplay specialties)"]
        NOTIF_S["UserNotificationsService\n(SignalR + HTTP)"]
        THEME["ThemeService\n(dark/light/auto)"]
    end

    subgraph "Interceptors"
        AI["auth.interceptor\n(Bearer + 401 refresh)"]
        CI["correlationId.interceptor"]
        LI["loading.interceptor\n(spinner debounce 150ms)"]
        EI["error.interceptor\n(toast errors)"]
    end

    subgraph "Features"
        LANDING["LandingComponent\n(page publique + stats)"]
        DASH["DashboardComponent\n(role-aware: patient/doctor/admin)"]
        NEW_APPT["NewAppointmentComponent\n(formulaire de réservation)"]
        DOC_LIST["DoctorsListComponent\n(search + filters)"]
        DOC_DETAIL["DoctorDetailComponent\n(profil + booking)"]
        SCHEDULE["ScheduleManagementComponent\n(planning + blocages)"]
        CAL["WeeklyCalendarComponent\n(vue calendrier médecin)"]
        ADMIN["AdminDashboard\n+ UserList + AuditLogs\n+ ReviewModeration + SystemConfig"]
    end

    subgraph "Shared"
        AVAIL["AvailabilityGridComponent"]
        SPEC_SELECT["SpecialtySelectComponent\n(ControlValueAccessor)"]
        RATING["RatingStarsComponent"]
        CANCEL_M["CancelRescheduleModal"]
        AVATAR["AvatarUploadComponent"]
        VERIF["VerificationBannerComponent"]
    end

    AS --> NB
    AS --> NOTIF_S
    NB --> NOTIF_S
    AI --> TOKEN
    AI --> REFRESH
    DASH --> APPT_S
    DASH --> DOC_S
    NEW_APPT --> DOC_S
    NEW_APPT --> APPT_S
    NEW_APPT --> SPEC_SELECT
    DOC_LIST --> DOC_S
    DOC_LIST --> SPEC_SELECT
    DOC_DETAIL --> DOC_S
    DOC_DETAIL --> APPT_S
    DOC_DETAIL --> AVAIL
    DOC_DETAIL --> RATING
    SCHEDULE --> CAL
```

### 12.4 Diagramme de déploiement

```mermaid
graph LR
    subgraph "Docker Compose"
        UI["ui\nNginx + Angular dist\nPort: 4200"]
        API["api\nASP.NET Core 8\nPort: 8080"]
        SQL["sqlserver\nSQL Server 2022\nPort: 1433"]
        REDIS["redis\nRedis 7\nPort: 6379"]
    end

    BROWSER["🌐 Browser"] <-->|"HTTPS :4200"| UI
    UI <-->|"Proxy /api/*"| API
    API <-->|"EF Core"| SQL
    API <-->|"StackExchange.Redis"| REDIS
    API <-.->|"Twilio API"| TWILIO["📱 Twilio"]
    API <-.->|"SendGrid API"| SENDGRID["📧 SendGrid"]
    BROWSER <-->|"WebSocket /hubs/notifications"| API
```

---

## 13. 🚀 Recommandations

### 13.1 Améliorations techniques prioritaires

| Priorité | Amélioration | Justification |
|----------|-------------|---------------|
| 🔴 Haute | Migrer stockage fichiers vers Azure Blob/S3 | Local storage non scalable multi-pod |
| 🔴 Haute | Queue asynchrone pour SMS/Email | Latence et couplage fort actuels |
| 🟡 Moyenne | `MedicalHistory` JSON → tables structurées | Requêtes analytiques impossibles actuellement |
| 🟡 Moyenne | Refresh token fingerprinting (IP/UA) | Protection contre vol de token |
| 🟡 Moyenne | Pagination curseur (keyset) côté API | Meilleures performances sur grands ensembles |
| 🟢 Basse | Activer Application Insights | Monitoring production (déjà commenté dans Program.cs) |
| 🟢 Basse | PWA complète (push notifications) | ngsw-config.json déjà présent |

### 13.2 Refactoring suggéré

1. **`NotificationPreferencesJson`** : Extraire en table `NotificationPreferences` pour éviter les désérialisations répétées

2. **`DoctorAvailability.slotDurationMinutes`** : Ce champ existe côté frontend mais est géré par `Doctor.ConsultationDurationMinutes` côté backend → harmoniser

3. **Frontend — `NewAppointmentComponent`** : Pourrait être extrait en service de state machine pour faciliter les tests

4. **Admin stats** : Cache 10 min côté serveur — envisager un cache Redis avec invalidation sélective plutôt que TTL fixe

### 13.3 Bonnes pratiques à consolider

- ✅ Activer **nullable reference types** partout (activé dans le projet)
- ✅ Utiliser **`record`** pour les DTOs immuables
- ✅ Chiffrement AES-256 sur les données médicales sensibles
- ✅ Audit trail sur les actions sensibles admin
- ⬜ Ajouter **`CancellationToken`** aux méthodes SignalR Hub
- ⬜ Documenter les **index SQL** dans les configurations EF avec des commentaires explicatifs
- ⬜ Ajouter des **tests de charge** (dossier `tests/load/` existe mais vide)

---

## 14. 🛠️ Méthodologie de travail recommandée

### 14.1 Workflow de développement

```bash
# Backend — démarrage
dotnet run --project src/DoctorConnect.API/DoctorConnect.API.csproj
# → Drop + recreate DB + seed en Development

# Frontend
cd frontend && npm start
# → https://localhost:4200, proxy → https://localhost:7001

# Tests rapides
dotnet test tests/DoctorConnect.UnitTests/          # pas de DB requise
dotnet test tests/DoctorConnect.IntegrationTests/   # WebApplicationFactory
```

### 14.2 Ajouter une nouvelle fonctionnalité

```
1. Domain : Créer/modifier entité + enum dans DoctorConnect.Domain
2. Infrastructure : Ajouter configuration EF + migration
   dotnet ef migrations add <Nom> --project src/DoctorConnect.Infrastructure --startup-project src/DoctorConnect.API
3. Application : Créer DTOs + interface IXxxService + implémenter XxxService
4. API : Créer Controller + wiring DI dans ServiceCollectionExtensions
5. Frontend : Créer modèle TypeScript + service Angular + composant
```

### 14.3 Conventions de code

| Aspect | Convention |
|--------|-----------|
| **Entités** | PascalCase, héritent de `BaseEntity` |
| **DTOs** | Suffixe `Dto` ou `Request`/`Response` |
| **Services** | Interface `IXxxService` + implémentation `XxxService` |
| **Mappings** | Extension methods statiques dans `Mapping/XxxMappings.cs` |
| **Cache keys** | Format `entity:{id}:aspect:params` |
| **Angular** | Standalone components, `ChangeDetectionStrategy.OnPush`, Signals |
| **Nommage Angular** | `dc-` prefix pour composants maison |
| **HTTP réponses** | Toujours via `ApiResponse<T>` wrapper |

### 14.4 Git workflow recommandé
```
main            ← production-ready, protégée
├── develop     ← intégration continue
│   ├── feat/booking-v2
│   ├── fix/notification-scope
│   └── chore/update-dependencies
```

### 14.5 Variables d'environnement critiques
```json
// appsettings.json (à surcharger en production)
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=DoctorConnectDb;...",
    "Redis": "localhost:6379"
  },
  "JwtSettings": {
    "SecretKey": "MINIMUM_32_CHARS_CHANGE_IN_PROD",
    "AccessTokenExpiryMinutes": 15,
    "RefreshTokenExpiryDays": 7
  },
  "Twilio": { "AccountSid": "...", "AuthToken": "...", "FromNumber": "+216XXXXXXXX" },
  "SendGrid": { "ApiKey": "...", "SenderEmail": "noreply@doctorconnect.tn" },
  "DataProtection": { "Key": "MINIMUM_32_CHARS_AES256_KEY" }
}
```

---

## 15. 📚 Utilisation future du document

### 15.1 Générer des diagrammes UML
Tous les blocs de code Mermaid de la §12 peuvent être rendus directement dans :
- **GitHub / GitLab** (support natif Mermaid dans les .md)
- **draw.io** → Import from text → Mermaid
- **VS Code** avec extension "Mermaid Preview"
- **Claude / ChatGPT** : "Génère un diagramme de séquence pour le flux de reset password"

### 15.2 Onboarding développeurs
Ce document suffit pour qu'un nouveau développeur comprenne :
- L'architecture sans ouvrir Visual Studio
- Les 100+ endpoints et leurs conventions
- Les règles métier critiques (double-booking, vérification médecin, OTP, chiffrement médical)
- Les patterns utilisés (UoW, soft delete, EF query filters, signals Angular)
- Comment lancer l'application et ajouter une fonctionnalité

### 15.3 Prompts AI recommandés

**Générer un nouveau service :**
```
En te basant sur le projet DoctorConnect (Clean Architecture, ASP.NET Core 8, EF Core 8),
génère un service InsuranceService avec :
- Interface IInsuranceService dans Application/Interfaces
- Implémentation dans Application/Services
- DTOs dans Application/DTOs/Insurance
- Controller InsurancesController
Respecte les patterns existants : IUnitOfWork, ApiResponse<T>, ErrorMiddleware, DataAnnotations.
```

**Déboguer un bug :**
```
Dans DoctorConnect, [décris le bug]. 
Architecture : Clean Arch + EF Core soft delete (global query filters) + 
JWT avec claim "role" (pas ClaimTypes.Role).
Fichiers concernés : [liste].
```

**Générer des tests :**
```
Génère des tests xUnit pour AppointmentService.CreateAsync() en utilisant 
Moq pour IUnitOfWork et ICacheService.
Pattern existant dans tests/DoctorConnect.UnitTests/Services/AppointmentServiceTests.cs.
```

### 15.4 Métriques clés pour surveillance production

| Métrique | Seuil d'alerte | Source |
|----------|---------------|--------|
| Taux d'erreur 5xx | > 1% | RequestLoggingMiddleware |
| Latence P95 | > 500ms | Application Insights |
| Taux de no-show | > 20% | AdminStatsService |
| Notifications échouées | > 5% | FailedNotificationRetryService |
| Conflits de concurrence | > 0.1% | DbUpdateConcurrencyException logs |
| Cache hit rate Redis | < 70% | Redis INFO stats |

---

*Document mis à jour le 2026-05-09 à partir de l'analyse du code source de DoctorConnect.*  
*Stack : ASP.NET Core 8 · EF Core 8 · SQL Server 2022 · Redis 7 · Angular 17 · SignalR · Bootstrap 5*
