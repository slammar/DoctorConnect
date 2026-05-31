# DoctorConnect — Suite UML Complète (Mermaid.js)

> **Rendu recommandé** : [mermaid.live](https://mermaid.live) · GitHub (support natif) · VS Code (extension *Mermaid Preview*) · draw.io (Import → Mermaid)  
> **Dernière mise à jour** : 2026-05-09

---

## Table des matières

| # | Diagramme | Type |
|---|-----------|------|
| 1.1 | [Entités du Domaine](#11-class-diagram--domain-entities) | Class Diagram |
| 1.2 | [Couche Application — Services](#12-class-diagram--application-services) | Class Diagram |
| 1.3 | [Couche Infrastructure](#13-class-diagram--infrastructure-layer) | Class Diagram |
| 2.0 | [Vue Globale du Système](#20-global-sequence-diagram) | Sequence Diagram |
| 2.1 | [Authentification (Login)](#21-sequence--user-login) | Sequence Diagram |
| 2.2 | [Refresh Token Concurrent (401)](#22-sequence--concurrent-401--token-refresh) | Sequence Diagram |
| 2.3 | [Inscription Médecin + Vérification Admin](#23-sequence--doctor-registration--admin-verification) | Sequence Diagram |
| 2.4 | [Reset Mot de Passe par OTP](#24-sequence--otp-password-reset) | Sequence Diagram |
| 2.5 | [Prise de Rendez-vous](#25-sequence--appointment-booking) | Sequence Diagram |
| 2.6 | [Cycle de Vie d'un Rendez-vous](#26-sequence--appointment-lifecycle) | Sequence Diagram |
| 2.7 | [Détection No-Show (Background)](#27-sequence--no-show-auto-detection) | Sequence Diagram |
| 2.8 | [Configuration Planning Médecin](#28-sequence--doctor-schedule-management) | Sequence Diagram |
| 2.9 | [Génération de Créneaux](#29-sequence--time-slot-generation) | Sequence Diagram |
| 2.10 | [Notifications Temps Réel (SignalR)](#210-sequence--real-time-signalr-notification) | Sequence Diagram |
| 2.11 | [Historique Médical Chiffré](#211-sequence--medical-history-encryptiondecryption) | Sequence Diagram |
| 3.1 | [Use Case Global](#31-global-use-case-diagram) | Use Case Diagram |
| 3.2 | [Use Cases — Patient](#32-use-case--patient) | Use Case Diagram |
| 3.3 | [Use Cases — Médecin](#33-use-case--médecin) | Use Case Diagram |
| 3.4 | [Use Cases — Admin](#34-use-case--admin) | Use Case Diagram |
| 3.5 | [Use Cases — Staff](#35-use-case--staff) | Use Case Diagram |

---

## 1. CLASS DIAGRAMS

---

### 1.1 Class Diagram — Domain Entities

> **Description** : Représentation complète de la couche Domain. Toutes les entités héritent de `BaseEntity` (soft delete, timestamps, audit) sauf `AuditLog` et `SystemSetting` qui sont immuables/plats. Les relations reflètent les foreign keys réelles de la base de données. Les enums sont affichés comme stéréotypes pour garder le diagramme lisible.

```mermaid
classDiagram
    direction TB

    class BaseEntity {
        <<abstract>>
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
        +DateTime? RefreshTokenExpiryTime
        +DateTime? RefreshTokenIssuedAt
        +string? ProfilePictureUrl
        +string? Address
        +string? City
        +string? NotificationPreferencesJson
        +string? PhoneVerificationCode
        +DateTime? PhoneVerificationExpiry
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
        +DateTime? ConfirmedAt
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
        +DateTime? SentAt
        +bool IsRead
        +DateTime? ReadAt
        +string? FailureReason
        +int RetryCount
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
        <<immutable>>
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
        <<configuration>>
        +Guid Id
        +string Key
        +string Value
        +string Category
        +string DataType
        +string? Description
        +DateTime? UpdatedAt
        +string? UpdatedBy
    }

    %% Inheritance from BaseEntity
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

    %% Core relationships
    User "1" --> "0..1" Doctor : is a
    User "1" --> "0..1" Patient : is a
    Doctor "*" --> "1" Specialty : belongs to
    Doctor "1" --> "*" DoctorAvailability : has schedule
    Doctor "1" --> "*" BlockedTime : has blocked periods
    Doctor "1" --> "*" Appointment : receives
    Doctor "1" --> "*" Review : receives
    User "1" --> "*" Notification : receives
    User "1" --> "*" Appointment : books as patient
    Patient "1" --> "*" PatientDocument : owns
    Appointment "1" --> "0..1" Review : generates
    Appointment "1" --> "*" Notification : triggers
    Appointment "1" --> "*" PatientDocument : referenced by
```

---

### 1.2 Class Diagram — Application Services

> **Description** : Architecture de la couche Application. Montre les 23 interfaces de service avec leurs méthodes clés, et les dépendances entre services. Les controllers API appellent ces interfaces (jamais les implémentations directement). Le `IUnitOfWork` est le seul point d'accès aux données pour tous les services.

```mermaid
classDiagram
    direction LR

    class IUnitOfWork {
        <<interface>>
        +IUserRepository Users
        +IDoctorRepository Doctors
        +IPatientRepository Patients
        +IAppointmentRepository Appointments
        +IAvailabilityRepository Availabilities
        +IReviewRepository Reviews
        +INotificationRepository Notifications
        +ISpecialtyRepository Specialties
        +IRepository~BlockedTime~ BlockedTimes
        +IRepository~PatientDocument~ PatientDocuments
        +SaveChangesAsync() Task~int~
        +ExecuteInTransactionAsync(op) Task
    }

    class IAuthService {
        <<interface>>
        +RegisterDoctorAsync(req) Task~AuthResponse~
        +RegisterPatientAsync(req) Task~AuthResponse~
        +LoginAsync(req) Task~AuthResponse~
        +RefreshTokenAsync(token) Task~AuthResponse~
        +ForgotPasswordAsync(phone) Task
        +ResetPasswordAsync(phone, otp, pass) Task
        +SendPhoneVerificationAsync(userId) Task
        +VerifyPhoneAsync(userId, otp) Task~AuthResponse~
        +ChangePasswordAsync(userId, old, new) Task
        +RevokeTokenAsync(userId) Task
    }

    class IAppointmentService {
        <<interface>>
        +CreateAsync(patientId, req) Task~AppointmentDetailDto~
        +GetByIdAsync(id, userId) Task~AppointmentDetailDto~
        +GetMyAppointmentsAsync(userId, query) Task~PagedResult~
        +GetPatientAppointmentsAsync(id, q) Task~PagedResult~
        +GetDoctorAppointmentsAsync(id, q) Task~PagedResult~
        +GetDoctorDailyScheduleAsync(id, date) Task~List~
        +ConfirmAsync(id, doctorId) Task~AppointmentDetailDto~
        +CancelAsync(id, userId, reason) Task~AppointmentDetailDto~
        +CompleteAsync(id, doctorId, notes) Task~AppointmentDetailDto~
        +RescheduleAsync(id, userId, req) Task~AppointmentDetailDto~
    }

    class IDoctorService {
        <<interface>>
        +SearchAsync(query) Task~PagedResult~
        +GetByIdAsync(id) Task~DoctorDetailDto~
        +GetMyProfileAsync(userId) Task~DoctorDetailDto~
        +UpdateProfileAsync(id, userId, req) Task~DoctorDetailDto~
        +GetStatisticsAsync(id, userId) Task~DoctorStatisticsDto~
        +GetAvailableSlotsAsync(id, date) Task~List~TimeSlotDto~~
        +GetAvailableSlotsRangeAsync(id, from, to) Task~Dictionary~
        +GetScheduleAsync(doctorId) Task~ScheduleDto~
        +SetScheduleAsync(id, userId, req) Task~ScheduleDto~
        +AddSlotAsync(id, userId, req) Task~DoctorAvailabilityDto~
        +UpdateSlotAsync(id, userId, slotId, req) Task
        +DeleteSlotAsync(id, userId, slotId) Task
        +ToggleSlotAsync(id, userId, slotId) Task
        +AddBlockedTimeAsync(id, userId, req) Task~BlockedTimeDto~
        +DeleteBlockedTimeAsync(id, userId, btId) Task
        +ApplyTemplateAsync(id, userId, req) Task~ScheduleDto~
        +GetSpecialtiesAsync() Task~List~SpecialtyDto~~
    }

    class IPatientService {
        <<interface>>
        +GetMyProfileAsync(userId) Task~PatientProfileDto~
        +GetProfileAsync(id) Task~PatientProfileDto~
        +UpdateMyProfileAsync(userId, req) Task~PatientProfileDto~
        +GetMedicalHistoryAsync(userId) Task~MedicalHistoryDto~
        +UpdateMedicalHistoryAsync(userId, req) Task
        +GetDocumentsAsync(id, userId) Task~List~
        +UploadDocumentAsync(id, userId, file, type) Task~PatientDocumentDto~
        +DeleteDocumentAsync(id, docId, userId) Task
    }

    class INotificationService {
        <<interface>>
        +GetMyNotificationsAsync(userId, q) Task~PagedResult~
        +GetUnreadCountAsync(userId) Task~int~
        +MarkAsReadAsync(id, userId) Task
        +MarkAllAsReadAsync(userId) Task
        +GetPreferencesAsync(userId) Task~NotificationPreferencesDto~
        +SavePreferencesAsync(userId, prefs) Task
        +DispatchAsync(userId, type, ch, tokens, apptId) Task
        +RetryFailedAsync(ct) Task
    }

    class IReviewService {
        <<interface>>
        +CreateAsync(patientId, req) Task~ReviewDto~
        +GetByDoctorIdAsync(doctorId, q) Task~PagedResult~
        +UpdateAsync(id, patientId, req) Task~ReviewDto~
        +DeleteAsync(id, userId) Task
        +GetPendingForDoctorAsync(doctorId, q) Task~PagedResult~
        +DoctorModerateAsync(id, doctorId, approve) Task
    }

    class IAdminService {
        <<interface>>
        +GetPendingDoctorsAsync(q) Task~PagedResult~
        +VerifyDoctorAsync(doctorId, req) Task~PendingDoctorDto~
        +CreateDoctorAsync(req) Task~DoctorDetailDto~
    }

    class IAdminStatsService {
        <<interface>>
        +GetDashboardStatsAsync() Task~AdminDashboardStatsDto~
        +GetAppointmentsOverTimeAsync(q) Task~List~DataPoint~~
        +GetRevenueOverTimeAsync(q) Task~List~DataPoint~~
        +GetSpecialtyStatsAsync() Task~List~SpecialtyStatDto~~
    }

    class IAdminUsersService {
        <<interface>>
        +SearchAsync(query) Task~PagedResult~
        +GetByIdAsync(id) Task~AdminUserDto~
        +ActivateAsync(userId, adminId) Task
        +DeactivateAsync(userId, adminId, reason) Task
        +DeleteAsync(userId, adminId) Task
        +ResetPasswordAsync(userId, adminId) Task
    }

    class IAuditLogQueryService {
        <<interface>>
        +SearchAsync(query) Task~PagedResult~
        +GetByIdAsync(id) Task~AuditLogDto~
        +GetEntityHistoryAsync(type, entityId) Task~List~
    }

    class ISystemSettingsService {
        <<interface>>
        +GetAllGroupedAsync() Task~Dictionary~
        +GetRawAsync(key) Task~string~
        +BulkSetAsync(updates) Task
    }

    class IDataProtectionService {
        <<interface>>
        +Encrypt(plaintext) string
        +Decrypt(ciphertext) string
    }

    class IAuditService {
        <<interface>>
        +LogAsync(action, entityType, entityId, old, new, isSuccess, error) Task
    }

    class ICacheService {
        <<interface>>
        +GetAsync~T~(key) Task~T~
        +SetAsync~T~(key, value, expiry) Task
        +RemoveAsync(key) Task
        +RemoveByPrefixAsync(prefix) Task
    }

    class ISignalRNotifier {
        <<interface>>
        +NotifyUserAsync(userId, notification, ct) Task
    }

    %% Service dependencies
    IAuthService --> IUnitOfWork : uses
    IAuthService --> ICacheService : OTP storage
    IAuthService --> INotificationService : welcome notif
    IAppointmentService --> IUnitOfWork : uses
    IAppointmentService --> ICacheService : invalidates slots
    IAppointmentService --> INotificationService : triggers
    IDoctorService --> IUnitOfWork : uses
    IDoctorService --> ICacheService : caches profiles/slots
    IPatientService --> IUnitOfWork : uses
    IPatientService --> IDataProtectionService : medical history
    INotificationService --> IUnitOfWork : persists
    INotificationService --> ISignalRNotifier : push
    IReviewService --> IUnitOfWork : uses
    IAdminService --> IUnitOfWork : uses
    IAdminService --> IAuditService : logs
    IAdminUsersService --> IAuditService : logs
```

---

### 1.3 Class Diagram — Infrastructure Layer

> **Description** : Couche Infrastructure — implémentations concrètes. Montre les repositories (héritant de GenericRepository), les services externes (Twilio, SendGrid, Redis) et les composants de sécurité. Chaque repository spécialisé ajoute des requêtes métier au-delà du CRUD de base.

```mermaid
classDiagram
    direction TB

    class GenericRepository~T~ {
        <<abstract>>
        #ApplicationDbContext _context
        #DbSet~T~ _set
        +GetByIdAsync(id, ct) Task~T~
        +AddAsync(entity, ct) Task
        +Update(entity) void
        +FindAsync(predicate, ct) Task~List~
        +FirstOrDefaultAsync(predicate, ct) Task~T~
        +CountAsync(predicate, ct) Task~int~
    }

    class AppointmentRepository {
        +GetWithDetailsAsync(id) Task~Appointment~
        +GetByPatientIdAsync(patientId, page, status) Task~List~
        +GetByDoctorIdAsync(doctorId, date) Task~List~
        +GetByDoctorUserIdAsync(userId, page, status) Task~List~
        +HasConflictAsync(doctorId, date, start, end) Task~bool~
        +GetConfirmedExpiredAsync(graceMins) Task~List~
        +GetUpcomingReminderableAsync(windowEnd) Task~List~
        +CountByPatientIdAsync(id, status) Task~int~
    }

    class DoctorRepository {
        +SearchAsync(term, specialtyId, city, date, minRating, lat, lng, sortBy, page) Task~List~
        +GetWithAvailabilitiesAsync(id) Task~Doctor~
        +GetWithUserAsync(id) Task~Doctor~
        +IsLicenseTakenAsync(license) Task~bool~
        +GetByUserIdAsync(userId) Task~Doctor~
    }

    class PatientRepository {
        +GetByUserIdAsync(userId) Task~Patient~
        +GetWithDetailsAsync(id) Task~Patient~
    }

    class UserRepository {
        +FindByEmailAsync(email) Task~User~
        +FindByPhoneAsync(phone) Task~User~
        +FindByEmailOrPhoneAsync(identifier) Task~User~
        +FindByRefreshTokenAsync(token) Task~User~
        +IsEmailTakenAsync(email) Task~bool~
        +IsPhoneTakenAsync(phone) Task~bool~
    }

    class AvailabilityRepository {
        +GetByDoctorIdAsync(doctorId) Task~List~
        +GetActiveByDoctorAndDayAsync(doctorId, day) Task~List~
    }

    class NotificationRepository {
        +GetByUserIdAsync(userId, page, unreadOnly) Task~List~
        +GetUnreadCountAsync(userId) Task~int~
        +GetFailedForRetryAsync(maxRetries) Task~List~
        +MarkAllAsReadAsync(userId) Task
    }

    class ReviewRepository {
        +GetByDoctorIdAsync(doctorId, page, verifiedOnly) Task~List~
        +GetPendingForDoctorAsync(doctorId, page) Task~List~
        +ExistsForAppointmentAsync(appointmentId) Task~bool~
    }

    class SpecialtyRepository {
        +GetActiveAsync() Task~List~
        +GetByCodeAsync(code) Task~Specialty~
    }

    class CacheService {
        -IDistributedCache _cache
        -JsonSerializerOptions _jsonOptions
        +GetAsync~T~(key, ct) Task~T~
        +SetAsync~T~(key, value, expiry, ct) Task
        +RemoveAsync(key, ct) Task
        +RemoveByPrefixAsync(prefix, ct) Task
    }

    class TwilioSmsService {
        -TwilioOptions _options
        +SendAsync(to, message, ct) Task
    }

    class SendGridEmailService {
        -SendGridOptions _options
        +SendAsync(to, subject, htmlBody, ct) Task
    }

    class LocalStorageService {
        -StorageOptions _options
        +SaveAsync(file, folder) Task~string~
        +DeleteAsync(relativePath) Task
    }

    class DataProtectionService {
        -byte[] _key
        +Encrypt(plaintext) string
        +Decrypt(cipherBase64) string
        -AesGcm algorithm
    }

    class BcryptPasswordHasher {
        +HashPassword(password) string
        +VerifyPassword(password, hash) bool
    }

    class AuditService {
        -ApplicationDbContext _context
        -IHttpContextAccessor _accessor
        +LogAsync(action, type, id, old, new, success, err) Task
        -GetCurrentUserId() Guid
        -GetClientIpAddress() string
        -GetCorrelationId() string
    }

    class JwtService {
        -JwtSettings _settings
        +GenerateAccessToken(user) string
        +GenerateRefreshToken() string
        +GetPrincipalFromExpiredToken(token) ClaimsPrincipal
        +ValidateToken(token) bool
    }

    class HubContextSignalRNotifier {
        -IHubContext~NotificationHub~ _hub
        +NotifyUserAsync(userId, notification, ct) Task
    }

    class ApplicationDbContext {
        +DbSet~User~ Users
        +DbSet~Doctor~ Doctors
        +DbSet~Patient~ Patients
        +DbSet~Appointment~ Appointments
        +DbSet~DoctorAvailability~ DoctorAvailabilities
        +DbSet~BlockedTime~ BlockedTimes
        +DbSet~Review~ Reviews
        +DbSet~Notification~ Notifications
        +DbSet~PatientDocument~ PatientDocuments
        +DbSet~Specialty~ Specialties
        +DbSet~AuditLog~ AuditLogs
        +DbSet~SystemSetting~ SystemSettings
        +SaveChangesAsync(ct) Task~int~
        #OnModelCreating(builder) void
    }

    class UnitOfWork {
        -ApplicationDbContext _context
        +IAppointmentRepository Appointments
        +IDoctorRepository Doctors
        +IPatientRepository Patients
        +IUserRepository Users
        +IAvailabilityRepository Availabilities
        +INotificationRepository Notifications
        +IReviewRepository Reviews
        +ISpecialtyRepository Specialties
        +SaveChangesAsync(ct) Task~int~
        +ExecuteInTransactionAsync(op) Task
    }

    %% Inheritance
    GenericRepository~T~ <|-- AppointmentRepository
    GenericRepository~T~ <|-- DoctorRepository
    GenericRepository~T~ <|-- PatientRepository
    GenericRepository~T~ <|-- UserRepository
    GenericRepository~T~ <|-- AvailabilityRepository
    GenericRepository~T~ <|-- NotificationRepository
    GenericRepository~T~ <|-- ReviewRepository
    GenericRepository~T~ <|-- SpecialtyRepository

    %% UoW aggregates repositories
    UnitOfWork --> AppointmentRepository : exposes
    UnitOfWork --> DoctorRepository : exposes
    UnitOfWork --> PatientRepository : exposes
    UnitOfWork --> UserRepository : exposes
    UnitOfWork --> AvailabilityRepository : exposes
    UnitOfWork --> NotificationRepository : exposes
    UnitOfWork --> ReviewRepository : exposes
    UnitOfWork --> SpecialtyRepository : exposes
    UnitOfWork --> ApplicationDbContext : wraps
```

---

## 2. SEQUENCE DIAGRAMS

> **Notation BCE → Hexagonale** :
> | Stéréotype | Rôle dans l'Hexagone | Exemples |
> |---|---|---|
> | `«boundary»` | Adaptateur primaire (driving) ou secondaire (driven) | Controllers, Angular Components, Interceptors, Repositories, Twilio, Redis, Background Services |
> | `«port»` | Interface de croisement de la frontière hexagonale | IAuthService, IAppointmentService, IUnitOfWork, ICacheService |
> | `«control»` | Service de cas d'utilisation (cœur de l'hexagone) | AuthService, AppointmentService, DoctorService, NotificationService |
> | `«entity»` | Objet du domaine métier | User, Doctor, Appointment, Patient |
>
> Le flux imposé est : **`«boundary»` Adaptateur → `«port»` Interface → `«control»` Service → `«entity»` Domaine → `«port»` Port secondaire → `«boundary»` Adaptateur secondaire**

---

### 2.0 Global Sequence Diagram

> **Description** : Vue de haut niveau du workflow principal de DoctorConnect. Chaque phase montre explicitement le passage de frontière hexagonale : l'adaptateur primaire (Angular SPA / API Controller) appelle le port (interface applicative), le service de cas d'utilisation orchestre le domaine, et les ports secondaires délèguent aux adaptateurs d'infrastructure (DB, Redis, Twilio, SignalR).

```mermaid
sequenceDiagram
    actor P as 👤 Patient
    actor D as 👨‍⚕️ Médecin
    actor A as 🔧 Admin

    %% Adaptateurs Primaires (Driving Side)
    participant FE as «boundary» Angular SPA
    participant API as «boundary» API Controllers

    %% Services de Cas d'Utilisation (Hexagone)
    participant AuthSvc as «control» AuthService
    participant ApptSvc as «control» AppointmentService
    participant DocSvc as «control» DoctorService
    participant NotifSvc as «control» NotificationService

    %% Ports Secondaires (Driven Side)
    participant IUoW as «port» IUnitOfWork
    participant ICache as «port» ICacheService
    participant ISms as «port» ISmsService
    participant ISR as «port» ISignalRNotifier

    %% Adaptateurs Secondaires
    participant DB as «boundary» SQL Server
    participant Redis as «boundary» Redis Cache
    participant Twilio as «boundary» Twilio SMS
    participant HUB as «boundary» SignalR Hub
    participant BG as «boundary» Background Services

    rect rgb(220, 240, 255)
        Note over P, API: Phase 1 — Inscription & Vérification
        P->>FE: S'inscrit (email, téléphone, MDP)
        FE->>API: POST /auth/register/patient
        Note over API,AuthSvc: «boundary» → «port» IAuthService → «control»
        API->>AuthSvc: RegisterPatientAsync(request)
        AuthSvc->>IUoW: Users.Add + Patients.Add
        IUoW->>DB: INSERT Users, Patients
        AuthSvc-->>API: AuthResponse (JWT + refresh token)
        API-->>FE: 201 Created { accessToken, refreshToken }
        FE-->>P: Connecté — tableau de bord
    end

    rect rgb(255, 240, 220)
        Note over D, API: Phase 2 — Médecin s'inscrit (en attente vérification)
        D->>FE: S'inscrit (licence, spécialité, email)
        FE->>API: POST /auth/register/doctor
        Note over API,AuthSvc: «boundary» → «port» IAuthService → «control»
        API->>AuthSvc: RegisterDoctorAsync(request)
        AuthSvc->>IUoW: ExecuteInTransactionAsync → INSERT User + Doctor (IsVerified=false)
        IUoW->>DB: INSERT Users, Doctors
        AuthSvc--)ISms: SendAsync (fire-and-forget)
        ISms->>Twilio: SMS admins "Nouveau médecin en attente"

        A->>API: PATCH /admin/doctors/{id}/verify
        Note over API,AuthSvc: «boundary» → «port» IAdminService → «control»
        API->>AuthSvc: VerifyDoctorAsync(id, approve=true)
        AuthSvc->>IUoW: UPDATE Doctor SET IsVerified=true, VerifiedAt=now
        IUoW->>DB: UPDATE Doctors
        AuthSvc->>ISms: SendAsync
        ISms->>Twilio: SMS médecin "Profil approuvé !"
    end

    rect rgb(220, 255, 220)
        Note over P, Redis: Phase 3 — Recherche & Prise de RDV
        P->>FE: Cherche médecin (spécialité, ville)
        FE->>API: GET /doctors?specialty=CARDIO&city=Tunis
        Note over API,DocSvc: «boundary» → «port» IDoctorService → «control»
        API->>DocSvc: SearchAsync(filters)
        DocSvc->>ICache: GetAsync("doctors:search:...")
        ICache->>Redis: GET key
        alt Cache MISS
            DocSvc->>IUoW: Doctors.SearchAsync(...)
            IUoW->>DB: SELECT Doctors WHERE IsVerified=true
            DB-->>IUoW: DoctorSummaryDto[]
            DocSvc->>ICache: SetAsync(key, results, 30s)
            ICache->>Redis: SET key
        end
        API-->>FE: DoctorSummaryDto[]

        P->>FE: Confirme le RDV (créneau 14h30)
        FE->>API: POST /appointments
        Note over API,ApptSvc: «boundary» → «port» IAppointmentService → «control»
        API->>ApptSvc: CreateAsync(patientUserId, request)
        ApptSvc->>IUoW: HasConflictAsync() → 0 conflit
        IUoW->>DB: SELECT (index filtré Status NOT IN 2,4)
        ApptSvc->>IUoW: ExecuteInTransactionAsync → INSERT Appointment (Pending)
        IUoW->>DB: INSERT Appointments
        ApptSvc->>ICache: RemoveByPrefixAsync (slots + appointments)
        ICache->>Redis: DEL prefixed keys
        API-->>FE: 201 AppointmentDetailDto
    end

    rect rgb(255, 220, 255)
        Note over D, HUB: Phase 4 — Notification Temps Réel
        ApptSvc--)NotifSvc: DispatchAsync (fire-and-forget)
        Note over ApptSvc,NotifSvc: «control» → «port» INotificationService → «control»
        NotifSvc->>IUoW: INSERT Notification (InApp)
        IUoW->>DB: INSERT Notifications
        NotifSvc->>ISR: NotifyUserAsync(doctorId, notification)
        ISR->>HUB: Clients.Group("user:{id}").SendAsync
        HUB-->>FE: WebSocket "NewNotification"
        Note over FE: Badge cloche +1, son, notif navigateur
        NotifSvc--)ISms: SendAsync async
        ISms->>Twilio: SMS médecin
    end

    rect rgb(255, 255, 220)
        Note over D, P: Phase 5 — Confirmation & Rappel
        D->>FE: Confirme le RDV
        FE->>API: PATCH /appointments/{id}/confirm
        Note over API,ApptSvc: «boundary» → «port» IAppointmentService → «control»
        API->>ApptSvc: ConfirmAsync(appointmentId, doctorUserId)
        ApptSvc->>IUoW: UPDATE Status=Confirmed, ConfirmedAt=now
        IUoW->>DB: UPDATE Appointments
        ApptSvc--)NotifSvc: SMS + InApp patient (fire-and-forget)
        NotifSvc->>ISms: "RDV confirmé ✓"
        ISms->>Twilio: SMS patient

        Note over BG,DB: Timer 1h — AppointmentReminderService
        BG->>IUoW: GetUpcomingReminderableAsync(windowEnd)
        IUoW->>DB: SELECT RDV 24h sans ReminderSentAt
        BG->>ISms: SendAsync rappel
        ISms->>Twilio: SMS rappel patient
        BG->>IUoW: SET ReminderSentAt = now
        IUoW->>DB: UPDATE Appointments
    end

    rect rgb(220, 255, 255)
        Note over D, P: Phase 6 — Complétion & Avis
        D->>FE: Marque RDV terminé
        FE->>API: PATCH /appointments/{id}/complete
        Note over API,ApptSvc: «boundary» → «port» IAppointmentService → «control»
        API->>ApptSvc: CompleteAsync(appointmentId, doctorUserId, notes)
        ApptSvc->>IUoW: UPDATE Status=Completed, Notes=...
        IUoW->>DB: UPDATE Appointments
        ApptSvc--)NotifSvc: InApp patient "Laissez un avis"
        NotifSvc->>ISR: NotifyUserAsync
        ISR->>HUB: WebSocket push

        P->>FE: Laisse un avis (1-5 étoiles)
        FE->>API: POST /reviews
        API->>IUoW: INSERT Review (IsVerified=false)
        IUoW->>DB: INSERT Reviews
        A->>API: PATCH /admin/reviews/{id}/moderate
        API->>IUoW: UPDATE Review SET IsVerified=true + recalcule Doctor.Rating
        IUoW->>DB: UPDATE Reviews, Doctors
    end
```

---

### 2.1 Sequence — User Login

> **Description** : Flux d'authentification complet selon le pattern BCE/Hexagonal. Le `«boundary» LoginComponent` appelle le `«port» IAuthService` (adaptateur→port). Le `«control» AuthService` orchestre la validation du `«entity» User`, délègue le hash à `«boundary» BcryptPasswordHasher` et la génération JWT à `«boundary» JwtService` via le `«port» IUnitOfWork` pour persister le refresh token.

```mermaid
sequenceDiagram
    actor U as 👤 Utilisateur

    %% Adaptateurs Primaires (Driving Side)
    participant LoginComp as «boundary» LoginComponent
    participant AuthInter as «boundary» authInterceptor
    participant AngAuthSvc as «control» AuthService (Angular)
    participant TokenSvc as «boundary» TokenService

    %% Frontière hexagonale primaire
    participant AuthCtrl as «boundary» AuthController
    participant IAuthPort as «port» IAuthService

    %% Cas d'utilisation (Hexagone)
    participant AuthSvc as «control» AuthService

    %% Entité du domaine
    participant UserEnt as «entity» User

    %% Ports secondaires
    participant IUoWPort as «port» IUnitOfWork

    %% Adaptateurs secondaires
    participant UserRepo as «boundary» UserRepository
    participant Hasher as «boundary» BcryptPasswordHasher
    participant JwtSvc as «boundary» JwtService
    participant DB as SQL Server

    U->>LoginComp: Saisit email + mot de passe
    U->>LoginComp: Clic "Se connecter"
    LoginComp->>LoginComp: form.invalid ? markAllAsTouched + stop

    LoginComp->>AngAuthSvc: login({ email, password })
    AngAuthSvc->>AuthInter: HTTP POST /api/v1/auth/login
    AuthInter->>AuthInter: Ajoute X-Correlation-ID (route publique, pas de Bearer)
    AuthInter->>AuthCtrl: POST /api/v1/auth/login

    activate AuthCtrl
    AuthCtrl->>IAuthPort: LoginAsync(request)
    Note over AuthCtrl,IAuthPort: «boundary» Adaptateur → «port» Interface
    activate IAuthPort
    IAuthPort->>AuthSvc: LoginAsync(request)
    activate AuthSvc

    AuthSvc->>IUoWPort: Users.FindByEmailOrPhoneAsync(identifier)
    Note over AuthSvc,IUoWPort: «control» → «port» secondaire
    IUoWPort->>UserRepo: FindByEmailOrPhoneAsync(identifier)
    UserRepo->>DB: SELECT * FROM Users WHERE Email=@e OR PhoneNumber=@e AND IsDeleted=0
    DB-->>UserRepo: User row
    UserRepo-->>IUoWPort: User
    IUoWPort-->>AuthSvc: User

    alt User not found
        AuthSvc-->>IAuthPort: throw UnauthorizedException
        IAuthPort-->>AuthCtrl: 401 propagé
        AuthCtrl-->>LoginComp: 401 { code: "INVALID_CREDENTIALS" }
        LoginComp-->>U: "Email ou mot de passe incorrect"
    end

    AuthSvc->>UserEnt: check IsActive
    Note over AuthSvc,UserEnt: «control» interagit avec «entity»
    alt Account disabled
        AuthSvc-->>IAuthPort: throw UnauthorizedException("ACCOUNT_DISABLED")
        IAuthPort-->>AuthCtrl: 401
        AuthCtrl-->>LoginComp: 401
    end

    AuthSvc->>Hasher: VerifyPassword(request.Password, userEnt.PasswordHash)
    Note over AuthSvc,Hasher: délègue à l'adaptateur crypto
    Hasher-->>AuthSvc: bool isValid (Bcrypt.Verify)

    alt Password mismatch
        AuthSvc-->>IAuthPort: throw UnauthorizedException("INVALID_CREDENTIALS")
        IAuthPort-->>AuthCtrl: 401
        AuthCtrl-->>LoginComp: 401
    end

    AuthSvc->>JwtSvc: GenerateAccessToken(user)
    JwtSvc-->>AuthSvc: string accessToken (HS256, 15 min, claims: sub/email/role/is_active)

    AuthSvc->>JwtSvc: GenerateRefreshToken()
    JwtSvc-->>AuthSvc: string refreshToken (64 random bytes, base64)

    AuthSvc->>UserEnt: set RefreshToken, RefreshTokenExpiryTime, RefreshTokenIssuedAt
    Note over AuthSvc,UserEnt: mutation de l'«entity» dans le domaine
    AuthSvc->>IUoWPort: SaveChangesAsync()
    IUoWPort->>DB: UPDATE Users SET RefreshToken=..., RefreshTokenExpiryTime=...

    AuthSvc-->>IAuthPort: AuthResponse { accessToken, refreshToken, expiresAt, user }
    deactivate AuthSvc
    IAuthPort-->>AuthCtrl: AuthResponse
    deactivate IAuthPort
    AuthCtrl-->>AuthInter: 200 OK { success: true, data: AuthResponse }
    deactivate AuthCtrl
    AuthInter-->>AngAuthSvc: AuthResponse

    AngAuthSvc->>TokenSvc: setAccessToken(accessToken) → Signal (mémoire seulement)
    Note over AngAuthSvc,TokenSvc: «control» → «boundary» storage adapter
    AngAuthSvc->>TokenSvc: setRefreshToken(refreshToken) → localStorage "dc_refresh_token"
    AngAuthSvc->>AngAuthSvc: currentUser.set(decodeUserInfo()) → Signal mis à jour
    AngAuthSvc->>AngAuthSvc: _scheduleProactiveRefresh(expiresAt) → setTimeout 10min

    LoginComp-->>U: navigate(['/dashboard']) ou returnUrl
    Note over LoginComp: AppShell se charge, nav filtrée par rôle, SignalR connecté
```

---

### 2.2 Sequence — Concurrent 401 & Token Refresh

> **Description** : Cas le plus délicat du frontend — vue côté hexagone Angular. Le `«boundary» authInterceptor` est l'adaptateur HTTP primaire qui détecte les 401. Le `«control» TokenRefreshService` orchestre la file d'attente RxJS (Subject). Le `«control» AuthService (Angular)` appelle le `«port»` de refresh côté API. Le `«boundary» TokenService` est l'adaptateur de stockage (localStorage/mémoire).

```mermaid
sequenceDiagram
    %% Adaptateurs Primaires (Driving Side — Frontend)
    participant C as «boundary» Angular Components
    participant AI as «boundary» authInterceptor

    %% Services de Cas d'Utilisation — Hexagone Angular
    participant TRS as «control» TokenRefreshService
    participant AngAS as «control» AuthService (Angular)

    %% Adaptateur de stockage (Secondary — Frontend)
    participant TS as «boundary» TokenService

    %% Adaptateur secondaire distant (API = boundary côté frontend)
    participant API as «boundary» ASP.NET Core API

    Note over C: 3 composants font des requêtes simultanées
    par Requête A
        C->>AI: GET /appointments/my
    and Requête B
        C->>AI: GET /notifications
    and Requête C
        C->>AI: GET /doctors/me
    end

    AI->>API: GET /appointments/my (token expiré)
    AI->>API: GET /notifications (token expiré)
    AI->>API: GET /doctors/me (token expiré)

    API-->>AI: 401 (×3)

    rect rgb(255, 230, 200)
        Note over AI, TRS: «boundary» → «control» — Gestion concurrente des 401

        AI->>TRS: handleUnauthorized(reqA, next, authService)
        activate TRS
        Note over TRS: _isRefreshing == false → démarre le refresh
        TRS->>TRS: _isRefreshing = true

        AI->>TRS: handleUnauthorized(reqB, next, authService)
        Note over TRS: _isRefreshing == true → B s'abonne à _newToken$
        AI->>TRS: handleUnauthorized(reqC, next, authService)
        Note over TRS: _isRefreshing == true → C s'abonne à _newToken$
    end

    TRS->>AngAS: refreshToken()
    Note over TRS,AngAS: «control» → «control» (délègue à AuthService)
    AngAS->>TS: getRefreshToken() → localStorage "dc_refresh_token"
    TS-->>AngAS: refreshToken string
    AngAS->>API: POST /auth/refresh-token { refreshToken }
    Note over AngAS,API: «control» → «boundary» API (port externe)

    alt Refresh Success
        API-->>AngAS: 200 { accessToken: "nouveau...", refreshToken: "nouveau..." }
        AngAS->>TS: setAccessToken(nouveau) → Signal mémoire
        Note over AngAS,TS: «control» → «boundary» storage adapter
        AngAS->>TS: setRefreshToken(nouveau) → localStorage
        AngAS-->>TRS: AuthResponse
        TRS->>TRS: _newToken$.next(nouveauToken) → broadcast à B et C
        TRS->>TRS: _isRefreshing = false
        deactivate TRS

        rect rgb(200, 255, 200)
            Note over AI: Toutes les requêtes en attente reçoivent le nouveau token
            AI->>API: GET /appointments/my (nouveau Bearer)
            API-->>AI: 200 AppointmentsResult
            AI->>API: GET /notifications (nouveau Bearer)
            API-->>AI: 200 NotificationsResult
            AI->>API: GET /doctors/me (nouveau Bearer)
            API-->>AI: 200 DoctorProfileResult
        end

        AI-->>C: Réponses originales transparentes
        Note over C: L'utilisateur n'a rien vu — navigation continue

    else Refresh Failure (token expiré > 7j ou plafond absolu 30j)
        API-->>AngAS: 401
        AngAS-->>TRS: error
        TRS->>TS: clearTokens() — efface mémoire + localStorage
        TRS->>TRS: _newToken$.error(err) → broadcast erreur à B et C
        TRS->>TRS: _newToken$ = new Subject() — reset pour prochain cycle
        TRS->>TRS: _isRefreshing = false

        AI-->>C: Toutes les requêtes reçoivent l'erreur
        AI->>AI: router.navigate(['/auth/login?reason=session_expired'])
        Note over C: Bannière "Votre session a expiré" affichée
    end
```

---

### 2.3 Sequence — Doctor Registration & Admin Verification

> **Description** : Inscription médecin (validation unicité, transaction atomique User+Doctor, notification admin fire-and-forget) puis vérification admin. Deux frontières hexagonales distinctes : `«boundary» AuthController → «port» IAuthService → «control» AuthService` pour l'inscription, `«boundary» AdminController → «port» IAdminService → «control» AdminService` pour la vérification. L'`«entity» Doctor` est muté lors de la vérification et le `«control» AuditService` trace l'événement.

```mermaid
sequenceDiagram
    actor D as 👨‍⚕️ Médecin
    actor A as 🔧 Admin

    %% Adaptateurs Primaires
    participant FE as «boundary» Angular SPA
    participant AuthCtrl as «boundary» AuthController
    participant AdminCtrl as «boundary» AdminController

    %% Ports Primaires
    participant IAuthPort as «port» IAuthService
    participant IAdminPort as «port» IAdminService

    %% Cas d'Utilisation
    participant AuthSvc as «control» AuthService
    participant AdminSvc as «control» AdminService
    participant AuditSvc as «control» AuditService

    %% Entités du Domaine
    participant UserEnt as «entity» User
    participant DocEnt as «entity» Doctor

    %% Ports Secondaires
    participant IUoW as «port» IUnitOfWork
    participant ICache as «port» ICacheService
    participant ISms as «port» ISmsService
    participant IAudit as «port» IAuditService

    %% Adaptateurs Secondaires
    participant Hasher as «boundary» BcryptPasswordHasher
    participant DB as SQL Server
    participant Redis as «boundary» Redis Cache
    participant Twilio as «boundary» Twilio SMS

    rect rgb(220, 240, 255)
        Note over D, DB: Phase 1 — Inscription Médecin
        D->>FE: Remplit le formulaire (email, licence, spécialité, MDP)
        FE->>AuthCtrl: POST /auth/register/doctor
        Note over FE,AuthCtrl: «boundary» → «boundary» (HTTP)
        AuthCtrl->>IAuthPort: RegisterDoctorAsync(request)
        Note over AuthCtrl,IAuthPort: «boundary» Adaptateur → «port» Interface
        IAuthPort->>AuthSvc: RegisterDoctorAsync(request)
        activate AuthSvc

        AuthSvc->>IUoW: Users.IsEmailTakenAsync(email)
        IUoW->>DB: SELECT COUNT(*) FROM Users WHERE Email=@e → 0
        AuthSvc->>IUoW: Users.IsPhoneTakenAsync(phone)
        IUoW->>DB: SELECT COUNT(*) → 0
        AuthSvc->>IUoW: Doctors.IsLicenseTakenAsync(licenseNumber)
        IUoW->>DB: SELECT COUNT(*) → 0
        AuthSvc->>IUoW: Specialties.GetByIdAsync(specialtyId)
        IUoW->>DB: SELECT Specialties → found

        AuthSvc->>Hasher: HashPassword(request.Password)
        Note over AuthSvc,Hasher: «control» → «boundary» crypto adapter
        Hasher-->>AuthSvc: hashedPassword (Bcrypt coût 12)

        AuthSvc->>UserEnt: new User { Role=Doctor, IsVerified=false, PasswordHash=... }
        Note over AuthSvc,UserEnt: «control» crée l'«entity»
        AuthSvc->>DocEnt: new Doctor { UserId, IsVerified=false, IsAvailable=false }

        AuthSvc->>IUoW: ExecuteInTransactionAsync(() =>
        Note over AuthSvc,IUoW: «control» → «port» secondaire — transaction atomique
        IUoW->>DB: BEGIN TRANSACTION
        IUoW->>DB: INSERT INTO Users (Role=Doctor, IsActive=true)
        IUoW->>DB: INSERT INTO Doctors (IsVerified=false)
        IUoW->>DB: COMMIT

        AuthSvc-->>IAuthPort: AuthResponse { accessToken, user }
        deactivate AuthSvc
        IAuthPort-->>AuthCtrl: AuthResponse
        AuthCtrl-->>FE: 201 Created
        FE-->>D: Dashboard (rôle Doctor, profil non-vérifié)

        Note over AuthSvc: Fire-and-forget en arrière-plan
        AuthSvc--)ISms: SendAsync(admins, "Nouveau médecin: Dr. [Nom]")
        ISms->>Twilio: SMS admins
    end

    rect rgb(255, 240, 220)
        Note over A, Twilio: Phase 2 — Vérification par l'Admin
        A->>FE: Navigue vers Admin → Médecins en attente
        FE->>AdminCtrl: GET /admin/doctors/pending
        AdminCtrl->>IUoW: Doctors.GetPendingAsync()
        IUoW->>DB: SELECT * FROM Doctors WHERE IsVerified=false ORDER BY CreatedAt
        AdminCtrl-->>FE: PendingDoctorDto[]

        A->>FE: Clique "Approuver" sur Dr. Ben Ali
        FE->>AdminCtrl: PATCH /admin/doctors/{id}/verify { approve: true }
        Note over FE,AdminCtrl: «boundary» → «boundary» (HTTP)
        AdminCtrl->>IAdminPort: VerifyDoctorAsync(doctorId, { approve: true })
        Note over AdminCtrl,IAdminPort: «boundary» Adaptateur → «port» Interface
        IAdminPort->>AdminSvc: VerifyDoctorAsync(doctorId, approve=true)
        activate AdminSvc

        AdminSvc->>IUoW: Doctors.GetWithUserAsync(doctorId)
        IUoW->>DB: SELECT Doctor + User WHERE Id=@id
        DB-->>IUoW: Doctor + User

        AdminSvc->>DocEnt: IsVerified = true, VerifiedAt = UtcNow, RejectionNote = null
        Note over AdminSvc,DocEnt: «control» mute l'«entity» Doctor
        AdminSvc->>IUoW: SaveChangesAsync()
        IUoW->>DB: UPDATE Doctors SET IsVerified=1, VerifiedAt='...' WHERE Id=...

        AdminSvc->>ICache: RemoveAsync("doctor:{id}:detail")
        ICache->>Redis: DEL key
        AdminSvc->>ICache: RemoveByPrefixAsync("doctors:search:")
        ICache->>Redis: DEL prefixed keys

        AdminSvc->>ISms: SendAsync(doctor.PhoneNumber, "Dr. [Nom], votre profil est approuvé !")
        ISms->>Twilio: SMS médecin
        Twilio-->>D: 📱 "Votre profil DoctorConnect est visible aux patients"

        AdminSvc->>IAudit: LogAsync("VERIFY_DOCTOR", "Doctor", doctorId, old={IsVerified:false}, new={IsVerified:true})
        Note over AdminSvc,IAudit: «control» → «port» IAuditService
        IAudit->>AuditSvc: LogAsync(...)
        AuditSvc->>DB: INSERT INTO AuditLogs (Action, EntityType, EntityId, OldValues, NewValues, PerformedBy)

        AdminSvc-->>IAdminPort: PendingDoctorDto (IsVerified=true)
        deactivate AdminSvc
        IAdminPort-->>AdminCtrl: dto
        AdminCtrl-->>FE: 200 OK
        FE-->>A: Toast "Médecin approuvé"
    end
```

---

### 2.4 Sequence — OTP Password Reset

> **Description** : Réinitialisation de mot de passe par SMS OTP. Le `«boundary» ForgotPasswordComponent` appelle le `«port» IAuthService`. Le `«control» AuthService` applique les règles métier (cooldown 60s, max 5 tentatives, TTL 30 min) via le `«port» ICacheService` (Redis). La réponse est toujours 200 (ne révèle pas si le numéro existe). L'`«entity» User` est muté après validation OTP et toutes les sessions sont révoquées.

```mermaid
sequenceDiagram
    actor U as 👤 Utilisateur

    %% Adaptateurs Primaires
    participant FE as «boundary» ForgotPasswordComponent
    participant AuthCtrl as «boundary» AuthController

    %% Port Primaire
    participant IAuthPort as «port» IAuthService

    %% Cas d'Utilisation
    participant AuthSvc as «control» AuthService

    %% Entité du Domaine
    participant UserEnt as «entity» User

    %% Ports Secondaires
    participant IUoW as «port» IUnitOfWork
    participant ICache as «port» ICacheService
    participant ISms as «port» ISmsService

    %% Adaptateurs Secondaires
    participant UserRepo as «boundary» UserRepository
    participant Redis as «boundary» Redis Cache
    participant Twilio as «boundary» Twilio SMS
    participant DB as SQL Server

    rect rgb(220, 240, 255)
        Note over U, Twilio: Étape 1 — Demande d'OTP
        U->>FE: Saisit son numéro de téléphone
        U->>FE: Clic "Envoyer le code"
        FE->>AuthCtrl: POST /auth/forgot-password { phoneNumber: "+21612345678" }
        AuthCtrl->>IAuthPort: ForgotPasswordAsync("+21612345678")
        Note over AuthCtrl,IAuthPort: «boundary» → «port»
        IAuthPort->>AuthSvc: ForgotPasswordAsync("+21612345678")
        activate AuthSvc

        AuthSvc->>IUoW: Users.FindByPhoneAsync(phone)
        IUoW->>UserRepo: FindByPhoneAsync(phone)
        UserRepo->>DB: SELECT * FROM Users WHERE PhoneNumber = @phone

        alt Numéro inconnu
            DB-->>UserRepo: null
            AuthSvc-->>IAuthPort: return silencieux (sécurité — ne révèle pas l'absence)
            IAuthPort-->>AuthCtrl: success
            AuthCtrl-->>FE: 200 OK (même réponse intentionnellement)
        end

        DB-->>UserRepo: User row
        UserRepo-->>IUoW: User
        IUoW-->>AuthSvc: User

        AuthSvc->>ICache: GetAsync("auth:otp_cooldown:{userId}")
        Note over AuthSvc,ICache: «control» → «port» ICacheService
        ICache->>Redis: GET auth:otp_cooldown:{userId}

        alt Cooldown actif (< 60s depuis le dernier envoi)
            Redis-->>ICache: true
            ICache-->>AuthSvc: true
            AuthSvc-->>IAuthPort: return silencieux (anti-spam)
            IAuthPort-->>AuthCtrl: success
            AuthCtrl-->>FE: 200 OK
        end

        Redis-->>ICache: null (cooldown expiré)
        ICache-->>AuthSvc: null

        AuthSvc->>AuthSvc: otp = Random.Next(100000, 999999) → "482917"
        AuthSvc->>ICache: SetAsync("auth:otp:{userId}", "482917", TTL=30min)
        ICache->>Redis: SET auth:otp:{userId} "482917" EX 1800
        AuthSvc->>ICache: SetAsync("auth:otp_cooldown:{userId}", true, TTL=60s)
        ICache->>Redis: SET auth:otp_cooldown:{userId} true EX 60
        AuthSvc->>ICache: SetAsync("auth:otp_attempts:{userId}", 0, TTL=30min)
        ICache->>Redis: SET auth:otp_attempts:{userId} 0 EX 1800

        AuthSvc->>ISms: SendAsync(phone, "Votre code DoctorConnect : 482917")
        Note over AuthSvc,ISms: «control» → «port» ISmsService
        ISms->>Twilio: POST /Messages (Twilio API)
        Twilio-->>U: 📱 SMS reçu

        AuthSvc-->>IAuthPort: return
        deactivate AuthSvc
        IAuthPort-->>AuthCtrl: success
        AuthCtrl-->>FE: 200 { message: "Si ce numéro est enregistré, un OTP a été envoyé." }
        FE-->>U: "Entrez le code reçu par SMS"
    end

    rect rgb(255, 240, 220)
        Note over U, DB: Étape 2 — Vérification OTP + Nouveau MDP
        U->>FE: Saisit OTP "482917" + nouveau mot de passe
        FE->>AuthCtrl: POST /auth/reset-password { phone, otp, newPassword }
        AuthCtrl->>IAuthPort: ResetPasswordAsync(phone, otp, newPassword)
        Note over AuthCtrl,IAuthPort: «boundary» → «port»
        IAuthPort->>AuthSvc: ResetPasswordAsync(phone, otp, newPassword)
        activate AuthSvc

        AuthSvc->>IUoW: Users.FindByPhoneAsync(phone)
        IUoW->>DB: SELECT User
        DB-->>IUoW: User
        IUoW-->>AuthSvc: User

        AuthSvc->>ICache: GetAsync("auth:otp_attempts:{userId}")
        ICache->>Redis: GET auth:otp_attempts:{userId}
        Redis-->>ICache: 0
        ICache-->>AuthSvc: 0

        alt 5 tentatives atteintes
            AuthSvc-->>IAuthPort: throw BusinessRuleException("OTP_LOCKED")
            IAuthPort-->>AuthCtrl: 422
            AuthCtrl-->>FE: 422 "Trop de tentatives. Demandez un nouvel OTP."
        end

        AuthSvc->>ICache: GetAsync("auth:otp:{userId}")
        ICache->>Redis: GET auth:otp:{userId}

        alt OTP expiré (30 min écoulées)
            Redis-->>ICache: null
            ICache-->>AuthSvc: null
            AuthSvc-->>IAuthPort: throw BusinessRuleException("OTP_EXPIRED")
            IAuthPort-->>AuthCtrl: 422
            AuthCtrl-->>FE: 422 "L'OTP a expiré"
        end

        Redis-->>ICache: "482917"
        ICache-->>AuthSvc: "482917"

        AuthSvc->>ICache: IncrAsync("auth:otp_attempts:{userId}")
        ICache->>Redis: INCR auth:otp_attempts:{userId}

        alt OTP invalide (request.otp != storedOtp)
            AuthSvc-->>IAuthPort: throw BusinessRuleException("OTP_INVALID")
            IAuthPort-->>AuthCtrl: 422
            AuthCtrl-->>FE: 422 "Code OTP invalide"
        end

        Note over AuthSvc: OTP valide ✓
        AuthSvc->>AuthSvc: newHash = Bcrypt.HashPassword(newPassword, cost=12)
        AuthSvc->>UserEnt: PasswordHash = newHash
        AuthSvc->>UserEnt: RefreshToken = null (révoque TOUTES les sessions)
        AuthSvc->>UserEnt: RefreshTokenExpiryTime = null
        Note over AuthSvc,UserEnt: «control» mute l'«entity» User

        AuthSvc->>IUoW: SaveChangesAsync()
        IUoW->>DB: UPDATE Users SET PasswordHash=..., RefreshToken=null WHERE Id=...

        AuthSvc->>ICache: RemoveAsync("auth:otp:{userId}")
        ICache->>Redis: DEL auth:otp:{userId}
        AuthSvc->>ICache: RemoveAsync("auth:otp_attempts:{userId}")
        ICache->>Redis: DEL auth:otp_attempts:{userId}

        AuthSvc-->>IAuthPort: success
        deactivate AuthSvc
        IAuthPort-->>AuthCtrl: success
        AuthCtrl-->>FE: 200 "Mot de passe réinitialisé avec succès."
        FE-->>U: Redirige vers Login
    end
```

---

### 2.5 Sequence — Appointment Booking

> **Description** : Prise de rendez-vous avec la chaîne de validation complète. `«boundary» NewAppointmentComponent` → `«port» IAppointmentService` → `«control» AppointmentService` applique 5 validations métier en s'appuyant sur le `«port» IUnitOfWork`. Les `«entity» Appointment` et `«entity» Doctor` sont manipulés au cœur de l'hexagone. Le `«port» ICacheService` invalide les créneaux et le `«port» INotificationService` déclenche les notifications temps réel et SMS.

```mermaid
sequenceDiagram
    actor P as 👤 Patient

    %% Adaptateurs Primaires
    participant FE as «boundary» NewAppointmentComponent
    participant AuthInter as «boundary» authInterceptor
    participant ApptCtrl as «boundary» AppointmentsController

    %% Port Primaire
    participant IApptPort as «port» IAppointmentService

    %% Cas d'Utilisation
    participant ApptSvc as «control» AppointmentService

    %% Entités du Domaine
    participant DocEnt as «entity» Doctor
    participant ApptEnt as «entity» Appointment

    %% Ports Secondaires
    participant IUoW as «port» IUnitOfWork
    participant ICache as «port» ICacheService
    participant INotif as «port» INotificationService

    %% Adaptateurs Secondaires
    participant ApptRepo as «boundary» AppointmentRepository
    participant DocRepo as «boundary» DoctorRepository
    participant NotifSvc as «control» NotificationService
    participant ISR as «port» ISignalRNotifier
    participant HUB as «boundary» SignalR Hub
    participant ISms as «port» ISmsService
    participant Redis as «boundary» Redis Cache
    participant Twilio as «boundary» Twilio SMS
    participant DB as SQL Server

    P->>FE: Sélectionne médecin, date 20/05, créneau 14h30
    P->>FE: Remplit raison, présentiel, première visite
    P->>FE: Clic "Confirmer le rendez-vous"

    FE->>AuthInter: POST /api/v1/appointments
    AuthInter->>AuthInter: Ajoute Authorization: Bearer {token} + X-Correlation-ID
    AuthInter->>ApptCtrl: POST /api/v1/appointments

    activate ApptCtrl
    ApptCtrl->>ApptCtrl: CurrentUserId = Guid.Parse(User.FindFirst("sub"))
    ApptCtrl->>IApptPort: CreateAsync(patientUserId, request)
    Note over ApptCtrl,IApptPort: «boundary» Adaptateur → «port» Interface
    IApptPort->>ApptSvc: CreateAsync(patientUserId, request)
    activate ApptSvc

    rect rgb(255, 235, 235)
        Note over ApptSvc: Validation 1 — Délai minimum (règle métier domaine)
        ApptSvc->>ApptSvc: scheduledAt.ToUniversalTime() > UtcNow + 30min ?
        alt Trop tôt (< 30 min)
            ApptSvc-->>IApptPort: throw BusinessRuleException("APPOINTMENT_TOO_SOON")
            IApptPort-->>ApptCtrl: 422
            ApptCtrl-->>FE: 422 "Le RDV doit être dans ≥ 30 minutes"
        end
    end

    ApptSvc->>IUoW: Patients.GetByUserIdAsync(patientUserId)
    IUoW->>DB: SELECT * FROM Patients WHERE UserId = @id
    DB-->>IUoW: Patient ✓
    IUoW-->>ApptSvc: Patient

    rect rgb(255, 240, 220)
        Note over ApptSvc,DocEnt: Validation 2 — Médecin disponible («entity» Doctor)
        ApptSvc->>IUoW: Doctors.GetWithAvailabilitiesAsync(doctorId)
        IUoW->>DocRepo: GetWithAvailabilitiesAsync(doctorId)
        DocRepo->>DB: SELECT Doctor + Availabilities + BlockedTimes WHERE Id=@id
        DB-->>DocRepo: rows
        DocRepo-->>IUoW: Doctor
        IUoW-->>ApptSvc: Doctor

        ApptSvc->>DocEnt: check IsAvailable
        Note over ApptSvc,DocEnt: «control» interroge l'«entity»
        alt Médecin indisponible (IsAvailable=false)
            ApptSvc-->>IApptPort: throw BusinessRuleException("DOCTOR_UNAVAILABLE")
            IApptPort-->>ApptCtrl: 422
            ApptCtrl-->>FE: 422
        end
    end

    rect rgb(235, 255, 235)
        Note over ApptSvc,DocEnt: Validation 3 — Fenêtre de disponibilité hebdomadaire
        ApptSvc->>DocEnt: Availabilities.FirstOrDefault(a => a.DayOfWeek == Wednesday && a.StartTime <= 14:30 && a.EndTime >= 15:00)
        Note over ApptSvc,DocEnt: 2026-05-20 = Mercredi, endTime = 14:30 + 30min = 15:00
        alt Créneau hors disponibilités
            ApptSvc-->>IApptPort: throw BusinessRuleException("SLOT_NOT_AVAILABLE")
            IApptPort-->>ApptCtrl: 422
            ApptCtrl-->>FE: 422
        end
    end

    rect rgb(235, 235, 255)
        Note over ApptSvc,DocEnt: Validation 4 — Plages bloquées (en mémoire)
        ApptSvc->>DocEnt: BlockedTimes.Any(bt => bt.StartUtc <= scheduledAt && bt.EndUtc >= endTimeUtc)
        alt Créneau dans une plage bloquée
            ApptSvc-->>IApptPort: throw BusinessRuleException("DOCTOR_BLOCKED")
            IApptPort-->>ApptCtrl: 422
            ApptCtrl-->>FE: 422 "Médecin indisponible sur cette plage"
        end
    end

    rect rgb(255, 235, 255)
        Note over ApptSvc,DB: Validation 5 — Anti-double-booking (SQL + RowVersion)
        ApptSvc->>IUoW: Appointments.HasConflictAsync(doctorId, 2026-05-20, 14:30, 15:00)
        IUoW->>ApptRepo: HasConflictAsync(...)
        ApptRepo->>DB: SELECT COUNT(*) FROM Appointments WHERE DoctorId=@id AND Date='2026-05-20' AND StartTime < '15:00' AND EndTime > '14:30' AND Status NOT IN (2,4)
        Note over DB: Index filtré IX_Appointments_DoctorSlot_Active utilisé
        DB-->>ApptRepo: 0 (aucun conflit)
        ApptRepo-->>IUoW: false
        IUoW-->>ApptSvc: false ✓

        alt Conflit détecté
            ApptSvc-->>IApptPort: throw ConflictException("SLOT_CONFLICT")
            IApptPort-->>ApptCtrl: 409
            ApptCtrl-->>FE: 409 "Ce créneau vient d'être réservé"
        end
    end

    rect rgb(220, 255, 220)
        Note over ApptSvc,ApptEnt: Création en transaction — «entity» Appointment
        ApptSvc->>ApptEnt: new Appointment { PatientId, DoctorId, Date='2026-05-20', StartTime='14:30', EndTime='15:00', Status=Pending, Fee=80.00 }
        Note over ApptSvc,ApptEnt: «control» crée l'«entity» du domaine
        ApptSvc->>IUoW: ExecuteInTransactionAsync(() =>
        Note over ApptSvc,IUoW: «control» → «port» — retry-safe transaction
        IUoW->>DB: BEGIN TRANSACTION
        IUoW->>DB: INSERT INTO Appointments (RowVersion générée automatiquement)
        IUoW->>DB: COMMIT

        alt DbUpdateConcurrencyException (deux patients simultanés)
            Note over IUoW: RowVersion ne correspond plus
            IUoW-->>ApptSvc: throw DbUpdateConcurrencyException
            ApptSvc-->>IApptPort: throw ConflictException("SLOT_CONFLICT")
            IApptPort-->>ApptCtrl: 409
            ApptCtrl-->>FE: 409
        end
    end

    ApptSvc->>IUoW: Appointments.GetWithDetailsAsync(appointment.Id)
    IUoW->>DB: SELECT Appointment + Doctor + Patient + Specialty
    DB-->>IUoW: enriched data
    IUoW-->>ApptSvc: AppointmentDetailDto

    rect rgb(220, 240, 255)
        Note over ApptSvc,Redis: Invalidation cache multi-niveaux
        ApptSvc->>ICache: RemoveByPrefixAsync("patient:{patientId}:appointments:")
        ICache->>Redis: DEL prefixed keys
        ApptSvc->>ICache: RemoveByPrefixAsync("doctor:{doctorId}:appointments:")
        ICache->>Redis: DEL prefixed keys
        ApptSvc->>ICache: RemoveAsync("slots:doctor:{doctorId}:date:2026-05-20")
        ICache->>Redis: DEL key
    end

    ApptSvc-->>IApptPort: AppointmentDetailDto
    deactivate ApptSvc
    IApptPort-->>ApptCtrl: AppointmentDetailDto
    deactivate ApptCtrl
    ApptCtrl-->>FE: 201 Created { success: true, data: AppointmentDetailDto }
    FE-->>P: navigate(['/appointments/{id}'])

    rect rgb(255, 245, 200)
        Note over ApptSvc,Twilio: Notifications async fire-and-forget
        ApptSvc--)INotif: DispatchAsync(doctor.UserId, AppointmentCreated, [InApp, SMS], appointmentId)
        Note over ApptSvc,INotif: «control» → «port» INotificationService
        INotif->>NotifSvc: DispatchAsync(...)
        NotifSvc->>IUoW: INSERT Notification (UserId=doctorId, Type=AppointmentCreated, Channel=InApp)
        IUoW->>DB: INSERT Notifications
        NotifSvc->>ISR: NotifyUserAsync(doctorUserId, notifDto)
        Note over NotifSvc,ISR: «control» → «port» ISignalRNotifier
        ISR->>HUB: Clients.Group("user:{doctorId}").SendAsync("NewNotification")
        HUB-->>FE: WebSocket "NewNotification" (si médecin connecté)
        NotifSvc--)ISms: SendAsync(doctorPhone, "Nouveau RDV: Patient Ahmed le 20/05 à 14h30")
        ISms->>Twilio: POST /Messages (async)
    end
```

---

### 2.6 Sequence — Appointment Lifecycle

> **Description** : Les trois transitions du cycle de vie. Chaque flux suit le chemin `«boundary» Controller → «port» IAppointmentService → «control» AppointmentService → mutation «entity» Appointment → notification via «port» INotificationService`. Les règles métier (préavis 2h, vérification ownership, statut courant) vivent dans le `«control»`.

```mermaid
sequenceDiagram
    actor P as 👤 Patient
    actor D as 👨‍⚕️ Médecin

    %% Adaptateurs Primaires
    participant FE as «boundary» Angular SPA
    participant ApptCtrl as «boundary» AppointmentsController

    %% Port Primaire
    participant IApptPort as «port» IAppointmentService

    %% Cas d'Utilisation
    participant ApptSvc as «control» AppointmentService

    %% Entité du Domaine
    participant ApptEnt as «entity» Appointment

    %% Ports Secondaires
    participant IUoW as «port» IUnitOfWork
    participant INotif as «port» INotificationService
    participant ICache as «port» ICacheService
    participant ISR as «port» ISignalRNotifier

    %% Adaptateurs Secondaires
    participant NotifSvc as «control» NotificationService
    participant HUB as «boundary» SignalR Hub
    participant ISms as «port» ISmsService
    participant Twilio as «boundary» Twilio SMS
    participant Redis as «boundary» Redis Cache
    participant DB as SQL Server

    rect rgb(220, 255, 220)
        Note over D, Twilio: Flux A — Confirmation (Pending → Confirmed)
        D->>FE: Voit le RDV en attente, clique "Confirmer"
        FE->>ApptCtrl: PATCH /appointments/{id}/confirm
        ApptCtrl->>IApptPort: ConfirmAsync(appointmentId, doctorUserId)
        Note over ApptCtrl,IApptPort: «boundary» → «port»
        IApptPort->>ApptSvc: ConfirmAsync(appointmentId, doctorUserId)

        ApptSvc->>IUoW: Appointments.GetWithDetailsAsync(id)
        IUoW->>DB: SELECT Appointment + Doctor + Patient WHERE Id=@id
        DB-->>IUoW: Appointment (Status=Pending)
        IUoW-->>ApptSvc: Appointment

        ApptSvc->>ApptEnt: check DoctorId ownership
        Note over ApptSvc,ApptEnt: «control» interroge l'«entity»
        ApptSvc->>ApptEnt: check Status == Pending

        ApptSvc->>ApptEnt: Status = Confirmed, ConfirmedAt = UtcNow
        Note over ApptSvc,ApptEnt: «control» mute l'«entity»
        ApptSvc->>IUoW: SaveChangesAsync()
        IUoW->>DB: UPDATE Appointments SET Status=1, ConfirmedAt='...' WHERE Id=...

        ApptSvc--)INotif: DispatchAsync(patient.UserId, AppointmentConfirmed, [SMS, InApp])
        Note over ApptSvc,INotif: «control» → «port» INotificationService (fire-and-forget)
        INotif->>NotifSvc: DispatchAsync(...)
        NotifSvc->>ISms: "Votre RDV avec Dr. [Nom] du 20/05 à 14h30 est confirmé ✓"
        ISms->>Twilio: SMS
        Twilio-->>P: 📱 SMS
        NotifSvc->>ISR: NotifyUserAsync(patient.UserId)
        ISR->>HUB: WebSocket push

        IApptPort-->>ApptCtrl: AppointmentDetailDto (Status=Confirmed)
        ApptCtrl-->>FE: 200 OK
        FE-->>D: Toast "RDV confirmé"
    end

    rect rgb(255, 235, 235)
        Note over P, Twilio: Flux B — Annulation (→ Cancelled)
        P->>FE: Clique "Annuler", saisit raison
        FE->>ApptCtrl: PATCH /appointments/{id}/cancel { reason: "Empêchement professionnel" }
        ApptCtrl->>IApptPort: CancelAsync(appointmentId, patientUserId, reason)
        Note over ApptCtrl,IApptPort: «boundary» → «port»
        IApptPort->>ApptSvc: CancelAsync(appointmentId, patientUserId, reason)

        ApptSvc->>IUoW: Appointments.GetWithDetailsAsync(id)
        IUoW->>DB: SELECT Appointment + Doctor WHERE Id=@id
        DB-->>IUoW: Appointment (Status=Confirmed, Date=2026-05-20T14:30)
        IUoW-->>ApptSvc: Appointment

        ApptSvc->>ApptEnt: check ownership (patient ou médecin)
        ApptSvc->>ApptEnt: scheduledDateTime - UtcNow > 2h ?
        Note over ApptSvc,ApptEnt: règle métier dans l'«entity»
        alt Moins de 2h avant le RDV
            ApptSvc-->>IApptPort: throw BusinessRuleException("CANCELLATION_TOO_LATE")
            IApptPort-->>ApptCtrl: 422
            ApptCtrl-->>FE: 422 "Annulation impossible moins de 2h avant"
        end

        ApptSvc->>ApptEnt: Status = Cancelled, CancellationReason = reason
        Note over ApptSvc,ApptEnt: «control» mute l'«entity»
        ApptSvc->>IUoW: SaveChangesAsync()
        IUoW->>DB: UPDATE Appointments SET Status=2, CancellationReason=... WHERE Id=...

        ApptSvc->>ICache: RemoveAsync("slots:doctor:{doctorId}:date:...")
        ICache->>Redis: DEL key (créneaux redeviennent disponibles)

        ApptSvc--)INotif: DispatchAsync(doctor.UserId, AppointmentCancelled, SMS)
        INotif->>NotifSvc: DispatchAsync(...)
        NotifSvc->>ISms: "RDV du 20/05 à 14h30 annulé par le patient. Raison: ..."
        ISms->>Twilio: SMS
        Twilio-->>D: 📱 SMS

        IApptPort-->>ApptCtrl: AppointmentDetailDto (Status=Cancelled)
        ApptCtrl-->>FE: 200 OK
        FE-->>P: Badge statut "Annulé"
    end

    rect rgb(220, 240, 255)
        Note over D, HUB: Flux C — Completion (Confirmed → Completed)
        D->>FE: Après la consultation, clique "Marquer terminé"
        FE->>ApptCtrl: PATCH /appointments/{id}/complete { notes: "Prescription renouvelée..." }
        ApptCtrl->>IApptPort: CompleteAsync(appointmentId, doctorUserId, notes)
        Note over ApptCtrl,IApptPort: «boundary» → «port»
        IApptPort->>ApptSvc: CompleteAsync(appointmentId, doctorUserId, notes)

        ApptSvc->>IUoW: Appointments.GetWithDetailsAsync(id)
        IUoW->>DB: SELECT Appointment WHERE Id=@id
        DB-->>IUoW: Appointment (Status=Confirmed)
        IUoW-->>ApptSvc: Appointment

        ApptSvc->>ApptEnt: check Status == Confirmed
        ApptSvc->>ApptEnt: Status = Completed, Notes = notes
        Note over ApptSvc,ApptEnt: «control» mute l'«entity»
        ApptSvc->>IUoW: SaveChangesAsync()
        IUoW->>DB: UPDATE Appointments SET Status=3, Notes=... WHERE Id=...

        ApptSvc--)INotif: DispatchAsync(patient.UserId, AppointmentCompleted, InApp)
        INotif->>NotifSvc: DispatchAsync(...)
        NotifSvc->>ISR: NotifyUserAsync(patient.UserId)
        ISR->>HUB: Clients.Group("user:{patientId}").SendAsync("NewNotification")
        HUB-->>FE: WebSocket "Consultation terminée — Laissez un avis"

        IApptPort-->>ApptCtrl: AppointmentDetailDto (Status=Completed)
        ApptCtrl-->>FE: 200 OK
        FE-->>D: Toast "Consultation enregistrée"
        Note over P: POST /reviews maintenant accessible pour ce RDV
    end
```

---

### 2.7 Sequence — No-Show Auto-Detection

> **Description** : `«boundary» NoShowDetectionService` est un adaptateur primaire piloté par timer (IHostedService). Il appelle le `«port» IUnitOfWork` pour détecter les RDV expirés, mute directement les `«entity» Appointment` (Status→NoShow), puis déclenche le `«port» INotificationService` et le `«port» ICacheService`. La logique de détection (grâce 30 min) est une règle métier du domaine.

```mermaid
sequenceDiagram
    %% Adaptateur Primaire Timer-Driven
    participant BG as «boundary» NoShowDetectionService

    %% Ports Secondaires
    participant IUoW as «port» IUnitOfWork
    participant INotif as «port» INotificationService
    participant ICache as «port» ICacheService
    participant ISms as «port» ISmsService

    %% Entité du Domaine
    participant ApptEnt as «entity» Appointment

    %% Adaptateurs Secondaires
    participant ApptRepo as «boundary» AppointmentRepository
    participant NotifSvc as «control» NotificationService
    participant Redis as «boundary» Redis Cache
    participant Twilio as «boundary» Twilio SMS
    participant DB as SQL Server

    loop Toutes les 15 minutes
        BG->>BG: CancellationToken.IsCancellationRequested ? → stop

        BG->>IUoW: Appointments.GetConfirmedExpiredAsync(gracePeriodMinutes=30)
        Note over BG,IUoW: «boundary» → «port» secondaire
        IUoW->>ApptRepo: GetConfirmedExpiredAsync(30)
        ApptRepo->>DB: SELECT a.*, p.User, d.User FROM Appointments a JOIN ... WHERE a.Status = 1 AND DATEADD(minute, 30, CAST(a.AppointmentDate AS datetime) + CAST(a.StartTime AS time)) < GETUTCDATE() AND a.IsDeleted = 0
        Note over DB: Ex: RDV 14h30, heure actuelle 15h05 → dépasse la grâce de 30 min
        DB-->>ApptRepo: List~Appointment~ (avec Patient.User et Doctor.User)
        ApptRepo-->>IUoW: expired appointments
        IUoW-->>BG: List~Appointment~

        alt Aucun RDV expiré
            Note over BG: Rien à faire, await Task.Delay(15 min)
        else N RDV expirés
            loop Pour chaque Appointment expiré
                BG->>ApptEnt: Status = AppointmentStatus.NoShow
                Note over BG,ApptEnt: «boundary» mute l'«entity» (dans ce service, pas de «control» intermédiaire)
                BG->>IUoW: Appointments.Update(appointment)

                BG--)INotif: DispatchAsync(patient.UserId, AppointmentCancelled, SMS, tokens)
                Note over BG,INotif: fire-and-forget — «boundary» → «port»
                INotif->>NotifSvc: DispatchAsync(...)
                NotifSvc->>IUoW: INSERT Notification (IsSent=false)
                IUoW->>DB: INSERT Notifications
                NotifSvc->>ISms: SendAsync(patient.Phone, "Votre RDV du 20/05 à 14h30 avec Dr. Ben Ali a été marqué non-présenté.")
                ISms->>Twilio: POST /Messages

                BG--)INotif: DispatchAsync(doctor.UserId, AppointmentCancelled, SMS, tokens)
                INotif->>NotifSvc: DispatchAsync(...)
                NotifSvc->>ISms: SendAsync(doctor.Phone, "Le patient Ahmed Ben Salah ne s'est pas présenté le 20/05 à 14h30.")
                ISms->>Twilio: POST /Messages
            end

            BG->>IUoW: SaveChangesAsync()
            Note over BG,IUoW: «boundary» → «port» — persist batch
            IUoW->>DB: UPDATE Appointments SET Status=4 WHERE Id IN (...)

            BG->>ICache: RemoveByPrefixAsync("appointment:")
            Note over BG,ICache: «boundary» → «port» ICacheService
            ICache->>Redis: DEL prefixed keys
            BG->>ICache: RemoveByPrefixAsync("patient:")
            ICache->>Redis: DEL prefixed keys
            BG->>ICache: RemoveByPrefixAsync("doctor:")
            ICache->>Redis: DEL prefixed keys
        end

        BG->>BG: await Task.Delay(TimeSpan.FromMinutes(15))
    end
```

---

### 2.8 Sequence — Doctor Schedule Management

> **Description** : Deux flux de configuration du planning médecin. Dans les deux cas : `«boundary» ScheduleManagementComponent → «port» IDoctorService → «control» DoctorService → mutation des «entity» DoctorAvailability/BlockedTime → «port» IUnitOfWork → «boundary» DB`. La validation des chevauchements est une règle métier dans le `«control»`. Le `«port» ICacheService` invalide les créneaux mis en cache.

```mermaid
sequenceDiagram
    actor D as 👨‍⚕️ Médecin

    %% Adaptateurs Primaires
    participant FE as «boundary» ScheduleManagementComponent
    participant DocCtrl as «boundary» DoctorsController

    %% Port Primaire
    participant IDocPort as «port» IDoctorService

    %% Cas d'Utilisation
    participant DocSvc as «control» DoctorService

    %% Entités du Domaine
    participant DocEnt as «entity» Doctor
    participant AvailEnt as «entity» DoctorAvailability
    participant BlockEnt as «entity» BlockedTime

    %% Ports Secondaires
    participant IUoW as «port» IUnitOfWork
    participant ICache as «port» ICacheService

    %% Adaptateurs Secondaires
    participant Redis as «boundary» Redis Cache
    participant DB as SQL Server

    rect rgb(220, 240, 255)
        Note over D, Redis: Flux A — Remplacement du planning hebdomadaire
        D->>FE: Configure son planning (lundi 8h-12h et 14h-18h, mercredi 9h-17h)
        D->>FE: Clic "Enregistrer le planning"
        FE->>DocCtrl: PUT /doctors/{id}/schedule { slots: [{dayOfWeek:1, start:"08:00", end:"12:00"}, ...] }
        DocCtrl->>IDocPort: SetScheduleAsync(doctorId, requestingUserId, request)
        Note over DocCtrl,IDocPort: «boundary» → «port»
        IDocPort->>DocSvc: SetScheduleAsync(doctorId, requestingUserId, request)
        activate DocSvc

        DocSvc->>IUoW: Doctors.GetByUserIdAsync(requestingUserId)
        IUoW->>DB: SELECT * FROM Doctors WHERE UserId = @userId
        DB-->>IUoW: Doctor
        IUoW-->>DocSvc: Doctor

        DocSvc->>DocEnt: check doctor.Id == doctorId (ownership)
        Note over DocSvc,DocEnt: «control» interroge l'«entity»
        alt Ownership KO
            DocSvc-->>IDocPort: throw ForbiddenException("Accès interdit")
            IDocPort-->>DocCtrl: 403
            DocCtrl-->>FE: 403
        end

        DocSvc->>DocSvc: Validation anti-chevauchement — GroupBy(dayOfWeek) → vérifier plages
        Note over DocSvc: règle métier dans le «control»
        alt Chevauchement détecté (ex: 8h-12h ET 11h-15h le lundi)
            DocSvc-->>IDocPort: throw BusinessRuleException("SCHEDULE_OVERLAP")
            IDocPort-->>DocCtrl: 422
            DocCtrl-->>FE: 422 "Chevauchement détecté sur Lundi"
        end

        DocSvc->>IUoW: ExecuteInTransactionAsync(() =>
        Note over DocSvc,IUoW: «control» → «port» — transaction atomique
        IUoW->>DB: BEGIN TRANSACTION
        IUoW->>DB: UPDATE DoctorAvailabilities SET IsDeleted=1 WHERE DoctorId=@id (soft-delete)
        IUoW->>DB: INSERT INTO DoctorAvailabilities (DayOfWeek=1, StartTime='08:00', EndTime='12:00')
        IUoW->>DB: INSERT INTO DoctorAvailabilities (DayOfWeek=1, StartTime='14:00', EndTime='18:00')
        IUoW->>DB: INSERT INTO DoctorAvailabilities (DayOfWeek=3, StartTime='09:00', EndTime='17:00')
        IUoW->>DB: COMMIT

        DocSvc->>ICache: RemoveAsync("doctor:{id}:detail")
        ICache->>Redis: DEL key
        DocSvc->>ICache: RemoveByPrefixAsync("slots:doctor:{id}:date:")
        ICache->>Redis: DEL prefixed keys
        DocSvc->>ICache: RemoveByPrefixAsync("doctors:search:")
        ICache->>Redis: DEL prefixed keys

        DocSvc-->>IDocPort: ScheduleDto { slots: [...] }
        deactivate DocSvc
        IDocPort-->>DocCtrl: ScheduleDto
        DocCtrl-->>FE: 200 OK ScheduleDto
        FE-->>D: Toast "Planning mis à jour"
    end

    rect rgb(255, 240, 220)
        Note over D, Redis: Flux B — Ajout d'une plage bloquée (vacances)
        D->>FE: Ajoute une absence du 1er au 15 août
        FE->>DocCtrl: POST /doctors/{id}/blocked-times { start: "2026-08-01T00:00:00Z", end: "2026-08-15T23:59:59Z", type: "Vacation" }
        DocCtrl->>IDocPort: AddBlockedTimeAsync(doctorId, userId, request)
        Note over DocCtrl,IDocPort: «boundary» → «port»
        IDocPort->>DocSvc: AddBlockedTimeAsync(doctorId, userId, request)
        activate DocSvc

        DocSvc->>DocEnt: check ownership
        DocSvc->>DocSvc: Valide StartUtc < EndUtc et EndUtc < UtcNow + 2ans (règle domaine)

        DocSvc->>BlockEnt: new BlockedTime { DoctorId, StartUtc, EndUtc, Type=Vacation, Reason }
        Note over DocSvc,BlockEnt: «control» crée l'«entity»
        DocSvc->>IUoW: BlockedTimes.AddAsync(blockedTime)
        DocSvc->>IUoW: SaveChangesAsync()
        IUoW->>DB: INSERT INTO BlockedTimes (DoctorId, StartUtc='2026-08-01', EndUtc='2026-08-15', Type=0)

        loop Pour chaque date de la plage bloquée
            DocSvc->>ICache: RemoveAsync("slots:doctor:{id}:date:{date}")
            ICache->>Redis: DEL key
        end

        DocSvc-->>IDocPort: BlockedTimeDto
        deactivate DocSvc
        IDocPort-->>DocCtrl: BlockedTimeDto
        DocCtrl-->>FE: 201 Created BlockedTimeDto
        FE-->>D: Plage rouge affichée sur le calendrier hebdomadaire
    end
```

---

### 2.9 Sequence — Time Slot Generation

> **Description** : Algorithme de génération de créneaux. `«boundary» DoctorDetailComponent → «port» IDoctorService → «control» DoctorService` vérifie le cache via `«port» ICacheService`, puis charge le `«entity» Doctor` (disponibilités + RDV existants) via `«port» IUnitOfWork`. L'algorithme de génération et les règles `isBooked/isBlocked/isPast` sont de la logique du `«control»` opérant sur les `«entity»`.

```mermaid
sequenceDiagram
    %% Adaptateurs Primaires
    participant FE as «boundary» DoctorDetailComponent
    participant DocCtrl as «boundary» DoctorsController

    %% Port Primaire
    participant IDocPort as «port» IDoctorService

    %% Cas d'Utilisation
    participant DocSvc as «control» DoctorService

    %% Entité du Domaine
    participant DocEnt as «entity» Doctor

    %% Ports Secondaires
    participant ICache as «port» ICacheService
    participant IUoW as «port» IUnitOfWork

    %% Adaptateurs Secondaires
    participant DocRepo as «boundary» DoctorRepository
    participant ApptRepo as «boundary» AppointmentRepository
    participant Redis as «boundary» Redis Cache
    participant DB as SQL Server

    FE->>DocCtrl: GET /doctors/{id}/slots?date=2026-05-20
    DocCtrl->>IDocPort: GetAvailableSlotsAsync(doctorId, DateOnly.Parse("2026-05-20"))
    Note over DocCtrl,IDocPort: «boundary» → «port»
    IDocPort->>DocSvc: GetAvailableSlotsAsync(doctorId, date)
    activate DocSvc

    DocSvc->>ICache: GetAsync("slots:doctor:{id}:date:2026-05-20")
    Note over DocSvc,ICache: «control» → «port» ICacheService
    ICache->>Redis: GET slots:doctor:{id}:date:2026-05-20
    alt Cache HIT (TTL 30s)
        Redis-->>ICache: List~TimeSlotDto~ (sérialisé JSON)
        ICache-->>DocSvc: List~TimeSlotDto~
        DocSvc-->>IDocPort: (depuis cache)
        IDocPort-->>DocCtrl: List~TimeSlotDto~
        DocCtrl-->>FE: 200 OK (très rapide, aucune DB call)
    end
    Redis-->>ICache: null (Cache MISS)
    ICache-->>DocSvc: null

    DocSvc->>IUoW: Doctors.GetWithAvailabilitiesAsync(doctorId)
    Note over DocSvc,IUoW: «control» → «port» secondaire
    IUoW->>DocRepo: GetWithAvailabilitiesAsync(doctorId)
    DocRepo->>DB: SELECT d.*, a.*, bt.* FROM Doctors d LEFT JOIN DoctorAvailabilities a LEFT JOIN BlockedTimes bt WHERE d.Id=@id
    DB-->>DocRepo: Doctor + Availabilities + BlockedTimes
    DocRepo-->>IUoW: Doctor
    IUoW-->>DocSvc: Doctor

    DocSvc->>IUoW: Appointments.GetByDoctorForDateAsync(doctorId, 2026-05-20)
    IUoW->>ApptRepo: GetByDoctorForDateAsync(...)
    ApptRepo->>DB: SELECT * FROM Appointments WHERE DoctorId=@id AND AppointmentDate='2026-05-20' AND Status NOT IN (2,4)
    DB-->>ApptRepo: List~Appointment~ (ex: 10h00-10h30 déjà réservé)
    ApptRepo-->>IUoW: bookedAppointments
    IUoW-->>DocSvc: bookedAppointments

    DocSvc->>DocEnt: Availabilities.Where(a => a.DayOfWeek == Wednesday && a.IsActive)
    Note over DocSvc,DocEnt: «control» interroge l'«entity» — 2026-05-20 = Mercredi → window 9h00-17h00
    DocSvc->>DocSvc: isToday = (date == today) ? → false (date future)

    Note over DocSvc: Algorithme de génération — logique «control»
    loop Pour chaque fenêtre de disponibilité (9h00-17h00)
        loop current = 09:00 → current + ConsultationDuration <= 17:00
            DocSvc->>DocSvc: slotEnd = current + 30min
            DocSvc->>DocEnt: isBooked = bookedAppointments.Any(overlap avec [current, slotEnd])
            Note over DocSvc,DocEnt: 10:00-10:30 → isBooked = true
            DocSvc->>DocEnt: isBlocked = blockedTimes.Any(bt overlap [slotUtcStart, slotUtcEnd])
            DocSvc->>DocSvc: isPast = isToday && current < nowTime
            DocSvc->>DocSvc: slots.Add({ start, end, isAvailable: !isBooked&&!isBlocked&&!isPast })
            DocSvc->>DocSvc: current += ConsultationDuration (09:00→09:30→10:00→...)
        end
    end

    Note over DocSvc: Résultat: 16 créneaux (9h00-17h00/30min) — 1 réservé, reste disponible

    DocSvc->>ICache: SetAsync("slots:doctor:{id}:date:2026-05-20", slots, TTL=30s)
    ICache->>Redis: SET key slots EX 30

    DocSvc-->>IDocPort: List~TimeSlotDto~ [{ start:"09:00", isAvailable:true }, { start:"10:00", isAvailable:false, isBooked:true }, ...]
    deactivate DocSvc
    IDocPort-->>DocCtrl: List~TimeSlotDto~
    DocCtrl-->>FE: 200 OK List~TimeSlotDto~

    FE->>FE: Affiche la grille (disponibles en vert, réservés grisés, passés en gris clair)
```

---

### 2.10 Sequence — Real-time SignalR Notification

> **Description** : Flux complet de notification temps réel. Côté frontend, le `«boundary» UserNotificationsService` est l'adaptateur SignalR (établit la connexion WebSocket). Côté backend, le `«control» NotificationService` orchestre via le `«port» ISignalRNotifier` qui délègue au `«boundary» NotificationHub`. Les Signals Angular (`notifications`, `unreadCount`) sont gérés par le `«control»` frontend.

```mermaid
sequenceDiagram
    actor P as 👤 Patient (Browser)
    actor D as 👨‍⚕️ Médecin (Browser)

    %% Adaptateurs Frontend (Angular)
    participant FE_P as «boundary» Angular (Patient)
    participant FE_D as «boundary» Angular (Médecin)
    participant AppShell as «boundary» AppShellComponent
    participant UNS as «boundary» UserNotificationsService
    participant NotifBell as «boundary» NotificationBellComponent

    %% Service de Cas d'Utilisation — Frontend
    participant AngNotifSvc as «control» Angular Signal State

    %% Adaptateurs Backend
    participant API as «boundary» API Controllers
    participant HUB as «boundary» NotificationHub (SignalR)

    %% Port Backend
    participant INotif as «port» INotificationService
    participant ISR as «port» ISignalRNotifier

    %% Cas d'Utilisation Backend
    participant NotifSvc as «control» NotificationService

    %% Adaptateurs Secondaires
    participant IUoW as «port» IUnitOfWork
    participant DB as SQL Server

    rect rgb(220, 240, 255)
        Note over D, HUB: Phase 1 — Connexion WebSocket du Médecin (au login)
        D->>FE_D: Se connecte → AppShellComponent.ngOnInit()
        FE_D->>AppShell: ngOnInit()
        AppShell->>UNS: connect(userId)
        Note over AppShell,UNS: «boundary» → «boundary» SignalR adapter
        UNS->>UNS: import('@microsoft/signalr') — dynamic import (lazy loading)
        UNS->>HUB: HubConnectionBuilder().withUrl('/hubs/notifications', { accessTokenFactory: () => token }).withAutomaticReconnect([0,2000,10000,30000]).build()
        UNS->>HUB: connection.start()
        Note over UNS,HUB: WebSocket upgrade
        HUB->>HUB: OnConnectedAsync() → Groups.AddToGroupAsync(connectionId, "user:{doctorId}")
        HUB-->>UNS: Connected ✓
        UNS->>UNS: connection.on("NewNotification", handler)
        Note over UNS: «boundary» adaptateur en attente de messages WebSocket...
    end

    rect rgb(220, 255, 220)
        Note over P, DB: Phase 2 — Patient crée un RDV → Notification déclenchée
        P->>FE_P: Confirme le RDV
        FE_P->>API: POST /appointments { doctorId, scheduledAt, ... }
        API->>IUoW: INSERT Appointment (workflow complet — cf. 2.5)
        IUoW->>DB: INSERT Appointments

        API--)INotif: DispatchAsync(doctorUserId, AppointmentCreated, InApp, tokens, appointmentId)
        Note over API,INotif: «boundary» → «port» (fire-and-forget)
        INotif->>NotifSvc: DispatchAsync(...)
        activate NotifSvc

        NotifSvc->>NotifSvc: GetTemplateAsync(AppointmentCreated, French, { PatientName, Date, Time })
        Note over NotifSvc: règle dans le «control» — message = "Nouveau rendez-vous: Ahmed Ben Salah le 20/05 à 14h30"

        NotifSvc->>IUoW: INSERT Notification (UserId=doctorId, Type=0, Channel=InApp, IsSent=false)
        Note over NotifSvc,IUoW: «control» → «port»
        IUoW->>DB: INSERT Notifications

        NotifSvc->>ISR: NotifyUserAsync(doctorUserId, notifDto)
        Note over NotifSvc,ISR: «control» → «port» ISignalRNotifier
        ISR->>HUB: _hubContext.Clients.Group("user:{doctorId}").SendAsync("NewNotification", dto)
        HUB->>FE_D: WebSocket frame → event "NewNotification"

        NotifSvc->>IUoW: UPDATE Notification SET IsSent=true, SentAt=UtcNow
        IUoW->>DB: UPDATE Notifications
        deactivate NotifSvc
    end

    rect rgb(255, 240, 220)
        Note over D, NotifBell: Phase 3 — Réception et mise à jour UI temps réel
        FE_D->>UNS: handler("NewNotification", notificationDto)
        Note over FE_D,UNS: «boundary» WebSocket handler reçoit l'événement
        UNS->>AngNotifSvc: notifications.update(prev => [notification, ...prev])
        Note over UNS,AngNotifSvc: «boundary» → «control» — mise à jour des Signals
        UNS->>AngNotifSvc: unreadCount.update(n => n + 1)
        AngNotifSvc->>AngNotifSvc: badgeLabel = computed(() => count > 9 ? "9+" : count.toString())
        Note over AngNotifSvc: Signals mis à jour → re-render automatique (OnPush)

        AngNotifSvc-->>NotifBell: badgeLabel() change → re-render
        Note over FE_D,NotifBell: «boundary» composant relit le Signal «control»
        FE_D-->>D: Badge "1" s'affiche sur la cloche 🔔

        alt Onglet masqué (document.visibilityState === 'hidden')
            UNS->>D: new Notification("DoctorConnect", { body: "Nouveau RDV: Ahmed Ben Salah..." })
            D-->>D: 🔔 Notification native navigateur
        end
        UNS->>UNS: _playSound() → Audio API
        D-->>D: 🔊 Son de notification
    end

    rect rgb(235, 235, 255)
        Note over D, HUB: Phase 4 — Reconnexion automatique (si WebSocket coupé)
        HUB--xFE_D: Connexion perdue (timeout réseau)
        UNS->>UNS: onreconnecting() → log warning
        Note over UNS: withAutomaticReconnect([0, 2000, 10000, 30000]) ms
        UNS->>HUB: Retry 0s → 2s → 10s → 30s
        HUB-->>UNS: Reconnecté ✓
        UNS->>UNS: onreconnected() → rechargement notifications manquées
        UNS->>API: GET /notifications?unreadOnly=false (rechargement)
        API-->>UNS: List~NotificationDto~
        UNS->>AngNotifSvc: notifications.set(reloaded)
        UNS->>AngNotifSvc: unreadCount.set(count)
    end
```

---

### 2.11 Sequence — Medical History Encryption/Decryption

> **Description** : Chiffrement AES-256-GCM de l'historique médical. `«boundary» MedicalHistoryComponent → «port» IPatientService → «control» PatientService` sérialise le DTO en JSON puis délègue au `«port» IDataProtectionService`. Le `«boundary» DataProtectionService` est l'adaptateur cryptographique (AES-256-GCM). L'`«entity» Patient` stocke le blob chiffré opaque. À la lecture, le flux s'inverse.

```mermaid
sequenceDiagram
    actor PA as 👤 Patient

    %% Adaptateurs Primaires
    participant FE as «boundary» MedicalHistoryComponent
    participant PatCtrl as «boundary» PatientsController

    %% Port Primaire
    participant IPatPort as «port» IPatientService

    %% Cas d'Utilisation
    participant PatSvc as «control» PatientService

    %% Entité du Domaine
    participant PatEnt as «entity» Patient

    %% Ports Secondaires
    participant IUoW as «port» IUnitOfWork
    participant IDPPort as «port» IDataProtectionService

    %% Adaptateurs Secondaires
    participant DPS as «boundary» DataProtectionService (AES-256-GCM)
    participant PatRepo as «boundary» PatientRepository
    participant DB as SQL Server

    rect rgb(255, 240, 220)
        Note over PA, DB: Écriture — Mise à jour de l'historique médical
        PA->>FE: Modifie ses antécédents (diabète type 2, metformine 850mg)
        PA->>FE: Clic "Enregistrer"
        FE->>PatCtrl: PUT /patients/me/medical-history { conditions: ["Diabète type 2"], medications: [{ name: "Metformine", dose: "850mg" }], ... }
        PatCtrl->>IPatPort: UpdateMedicalHistoryAsync(userId, request)
        Note over PatCtrl,IPatPort: «boundary» → «port»
        IPatPort->>PatSvc: UpdateMedicalHistoryAsync(userId, request)
        activate PatSvc

        PatSvc->>IUoW: Patients.GetByUserIdAsync(userId)
        Note over PatSvc,IUoW: «control» → «port» secondaire
        IUoW->>PatRepo: GetByUserIdAsync(userId)
        PatRepo->>DB: SELECT * FROM Patients WHERE UserId=@id
        DB-->>PatRepo: Patient row
        PatRepo-->>IUoW: Patient
        IUoW-->>PatSvc: Patient

        PatSvc->>PatSvc: json = JsonSerializer.Serialize(request) → '{"conditions":["Diabète type 2"],"medications":[...]}'
        Note over PatSvc: sérialisation dans le «control» avant chiffrement

        PatSvc->>IDPPort: Encrypt(json)
        Note over PatSvc,IDPPort: «control» → «port» IDataProtectionService
        IDPPort->>DPS: Encrypt(json)
        activate DPS
        DPS->>DPS: nonce = RandomNumberGenerator.Fill(12 bytes) → [0x4A, 0x7F, ...]
        DPS->>DPS: using AesGcm(key: _key_32bytes, tagSizeInBytes: 16)
        DPS->>DPS: aes.Encrypt(nonce, plaintextBytes, ciphertext, tag)
        Note over DPS: AES-256-GCM : chiffre ET authentifie en une seule passe
        DPS->>DPS: combined = [nonce(12B)] + [tag(16B)] + [ciphertext(N)]
        DPS->>DPS: return Convert.ToBase64String(combined) → "TG8xKmP/3...base64..."
        DPS-->>IDPPort: encryptedBase64
        deactivate DPS
        IDPPort-->>PatSvc: encryptedBase64

        PatSvc->>PatEnt: MedicalHistory = encryptedBase64
        Note over PatSvc,PatEnt: «control» mute l'«entity» Patient
        PatSvc->>IUoW: SaveChangesAsync()
        IUoW->>DB: UPDATE Patients SET MedicalHistory='TG8xKmP/3...' WHERE UserId=@id
        Note over DB: Données illisibles en base sans la clé de déchiffrement (DI)

        PatSvc-->>IPatPort: success
        deactivate PatSvc
        IPatPort-->>PatCtrl: success
        PatCtrl-->>FE: 200 OK
        FE-->>PA: Toast "Historique médical enregistré"
    end

    rect rgb(220, 240, 255)
        Note over PA, DB: Lecture — Récupération et déchiffrement
        PA->>FE: Navigue vers son historique médical
        FE->>PatCtrl: GET /patients/me/medical-history
        PatCtrl->>IPatPort: GetMedicalHistoryAsync(userId)
        Note over PatCtrl,IPatPort: «boundary» → «port»
        IPatPort->>PatSvc: GetMedicalHistoryAsync(userId)
        activate PatSvc

        PatSvc->>IUoW: Patients.GetByUserIdAsync(userId)
        IUoW->>PatRepo: GetByUserIdAsync(userId)
        PatRepo->>DB: SELECT MedicalHistory FROM Patients WHERE UserId=@id
        DB-->>PatRepo: Patient { MedicalHistory: "TG8xKmP/3...base64..." }
        PatRepo-->>IUoW: Patient
        IUoW-->>PatSvc: Patient

        PatSvc->>PatEnt: read MedicalHistory (encryptedBase64)
        Note over PatSvc,PatEnt: «control» lit le champ chiffré de l'«entity»
        PatSvc->>IDPPort: Decrypt("TG8xKmP/3...base64...")
        Note over PatSvc,IDPPort: «control» → «port» IDataProtectionService
        IDPPort->>DPS: Decrypt(encryptedBase64)
        activate DPS
        DPS->>DPS: combined = Convert.FromBase64String(input)
        DPS->>DPS: nonce     = combined[0..12]   — premiers 12 octets
        DPS->>DPS: tag       = combined[12..28]  — octets 12 à 28 (tag auth)
        DPS->>DPS: ciphertext= combined[28..]   — reste du tableau
        DPS->>DPS: using AesGcm(key: _key_32bytes, tagSizeInBytes: 16)
        DPS->>DPS: aes.Decrypt(nonce, ciphertext, tag, plaintext)
        Note over DPS: Si tag invalide (données corrompues ou clé erronée) → exception → return null
        DPS-->>IDPPort: '{"conditions":["Diabète type 2"],"medications":[...]}'
        deactivate DPS
        IDPPort-->>PatSvc: plaintext JSON

        PatSvc->>PatSvc: JsonSerializer.Deserialize~MedicalHistoryDto~(decrypted)
        PatSvc-->>IPatPort: MedicalHistoryDto
        deactivate PatSvc
        IPatPort-->>PatCtrl: MedicalHistoryDto
        PatCtrl-->>FE: 200 OK MedicalHistoryDto
        FE-->>PA: Affiche l'historique lisible
    end
```

---

## 3. USE CASE DIAGRAMS

> **Note** : Mermaid ne supporte pas nativement le diagramme de cas d'utilisation UML. Les diagrammes ci-dessous utilisent `flowchart` pour simuler la notation UML (acteurs en ovale, cas d'utilisation en rectangle arrondi, frontière système en sous-graphe, `--` pour association, `-.->` pour `<<include>>` et `<<extend>>`).

---

### 3.1 Global Use Case Diagram

> **Description** : Vue complète du système avec tous les acteurs et l'ensemble des cas d'utilisation. Montre la frontière du système DoctorConnect et les relations d'héritage entre acteurs (Admin hérite de Staff, Staff a un sous-ensemble des droits Admin).

```mermaid
flowchart LR
    PatientActor(["👤 Patient"])
    DoctorActor(["👨‍⚕️ Médecin"])
    AdminActor(["🔧 Admin"])
    StaffActor(["📋 Staff"])
    TwilioActor(["📱 Twilio SMS"])
    SendGridActor(["📧 SendGrid"])
    SignalRActor(["⚡ SignalR Hub"])

    subgraph SYS["🏥 Système DoctorConnect"]

        subgraph AUTH["Authentification"]
            UC_login(["Se connecter"])
            UC_register(["S'inscrire"])
            UC_forgot(["Mot de passe oublié"])
            UC_reset(["Réinitialiser MDP (OTP)"])
            UC_verify_phone(["Vérifier le téléphone"])
            UC_refresh(["Renouveler le token"])
            UC_logout(["Se déconnecter"])
        end

        subgraph SEARCH["Découverte Médecins"]
            UC_search_doc(["Chercher un médecin"])
            UC_view_profile(["Voir profil médecin"])
            UC_view_slots(["Voir les créneaux"])
            UC_view_reviews(["Voir les avis"])
        end

        subgraph BOOKING["Rendez-vous"]
            UC_book(["Prendre un RDV"])
            UC_view_appt(["Voir ses RDV"])
            UC_cancel(["Annuler un RDV"])
            UC_reschedule(["Replanifier un RDV"])
            UC_confirm(["Confirmer un RDV"])
            UC_complete(["Marquer terminé"])
        end

        subgraph PATIENT_SPACE["Espace Patient"]
            UC_profile(["Gérer son profil"])
            UC_medical(["Gérer l'historique médical"])
            UC_docs(["Gérer les documents"])
            UC_review_submit(["Laisser un avis"])
        end

        subgraph DOCTOR_SPACE["Espace Médecin"]
            UC_schedule(["Configurer le planning"])
            UC_blocked(["Gérer les absences"])
            UC_stats(["Voir ses statistiques"])
            UC_review_moderate(["Modérer ses avis"])
            UC_template(["Appliquer un template"])
        end

        subgraph NOTIF["Notifications"]
            UC_notif_center(["Centre de notifications"])
            UC_notif_prefs(["Préférences notifications"])
            UC_realtime(["Recevoir en temps réel"])
        end

        subgraph ADMIN_SPACE["Administration"]
            UC_verify_doc(["Vérifier un médecin"])
            UC_manage_users(["Gérer les utilisateurs"])
            UC_mod_reviews(["Modérer les avis"])
            UC_audit(["Consulter les logs audit"])
            UC_config(["Configurer le système"])
            UC_specialties(["Gérer les spécialités"])
            UC_reports(["Exporter des rapports CSV"])
            UC_admin_stats(["Dashboard statistiques"])
        end
    end

    %% Patient associations
    PatientActor --- UC_login
    PatientActor --- UC_register
    PatientActor --- UC_forgot
    PatientActor --- UC_reset
    PatientActor --- UC_verify_phone
    PatientActor --- UC_search_doc
    PatientActor --- UC_view_profile
    PatientActor --- UC_view_slots
    PatientActor --- UC_view_reviews
    PatientActor --- UC_book
    PatientActor --- UC_view_appt
    PatientActor --- UC_cancel
    PatientActor --- UC_reschedule
    PatientActor --- UC_profile
    PatientActor --- UC_medical
    PatientActor --- UC_docs
    PatientActor --- UC_review_submit
    PatientActor --- UC_notif_center
    PatientActor --- UC_notif_prefs
    PatientActor --- UC_realtime

    %% Doctor associations
    DoctorActor --- UC_login
    DoctorActor --- UC_register
    DoctorActor --- UC_view_appt
    DoctorActor --- UC_confirm
    DoctorActor --- UC_cancel
    DoctorActor --- UC_complete
    DoctorActor --- UC_schedule
    DoctorActor --- UC_blocked
    DoctorActor --- UC_stats
    DoctorActor --- UC_review_moderate
    DoctorActor --- UC_template
    DoctorActor --- UC_notif_center
    DoctorActor --- UC_realtime

    %% Admin associations
    AdminActor --- UC_verify_doc
    AdminActor --- UC_manage_users
    AdminActor --- UC_mod_reviews
    AdminActor --- UC_audit
    AdminActor --- UC_config
    AdminActor --- UC_specialties
    AdminActor --- UC_reports
    AdminActor --- UC_admin_stats
    AdminActor --- UC_login

    %% Staff associations (subset of admin)
    StaffActor --- UC_manage_users
    StaffActor --- UC_mod_reviews
    StaffActor --- UC_login

    %% External systems
    TwilioActor --- UC_reset
    TwilioActor --- UC_verify_phone
    SendGridActor --- UC_register
    SignalRActor --- UC_realtime
```

---

### 3.2 Use Case — Patient

> **Description** : Tous les cas d'utilisation du rôle Patient avec les relations d'inclusion (<<include>>) et d'extension (<<extend>>). Le Patient peut s'inscrire sans email (téléphone seul), chercher des médecins, gérer ses RDV et son espace de santé.

```mermaid
flowchart TD
    Patient(["👤 Patient"])

    subgraph SYS["🏥 DoctorConnect — Périmètre Patient"]

        subgraph G1["🔐 Authentification"]
            S1(["S'inscrire par email"])
            S2(["S'inscrire par téléphone uniquement"])
            S3(["Se connecter"])
            S4(["Mot de passe oublié via SMS OTP"])
            S5(["Vérifier son téléphone"])
            S6(["Changer son mot de passe"])
            S7(["Se déconnecter"])
        end

        subgraph G2["🔍 Découverte Médecins"]
            S8(["Chercher un médecin"])
            S9(["Filtrer par spécialité"])
            S10(["Filtrer par ville"])
            S11(["Trier par note / tarif / distance"])
            S12(["Voir le profil complet du médecin"])
            S13(["Voir les avis publics"])
            S14(["Voir les créneaux disponibles"])
        end

        subgraph G3["📅 Gestion des Rendez-vous"]
            S15(["Prendre un rendez-vous"])
            S16(["Consulter ses rendez-vous"])
            S17(["Filtrer par statut"])
            S18(["Annuler un rendez-vous"])
            S19(["Replanifier un rendez-vous"])
            S20(["Voir le détail d'un RDV"])
        end

        subgraph G4["🏥 Espace Santé"]
            S21(["Mettre à jour son profil"])
            S22(["Uploader sa photo de profil"])
            S23(["Gérer son historique médical"])
            S24(["Uploader des documents médicaux"])
            S25(["Télécharger un document"])
            S26(["Supprimer un document"])
            S27(["Laisser un avis après une consultation"])
        end

        subgraph G5["🔔 Notifications"]
            S28(["Voir ses notifications"])
            S29(["Marquer comme lu"])
            S30(["Configurer les canaux (SMS/Email/InApp)"])
            S31(["Recevoir en temps réel via WebSocket"])
        end
    end

    Patient --> S1
    Patient --> S2
    Patient --> S3
    Patient --> S4
    Patient --> S5
    Patient --> S6
    Patient --> S7

    Patient --> S8
    S8 -.->|"<<include>>"| S3
    S9 -.->|"<<extend>>"| S8
    S10 -.->|"<<extend>>"| S8
    S11 -.->|"<<extend>>"| S8
    Patient --> S12
    Patient --> S13
    Patient --> S14

    Patient --> S15
    S15 -.->|"<<include>>"| S14
    Patient --> S16
    S17 -.->|"<<extend>>"| S16
    Patient --> S18
    Patient --> S19
    Patient --> S20

    Patient --> S21
    S22 -.->|"<<extend>>"| S21
    Patient --> S23
    Patient --> S24
    S25 -.->|"<<extend>>"| S24
    S26 -.->|"<<extend>>"| S24
    Patient --> S27
    S27 -.->|"<<include>>"| S20

    Patient --> S28
    S29 -.->|"<<extend>>"| S28
    Patient --> S30
    Patient --> S31
```

---

### 3.3 Use Case — Médecin

> **Description** : Périmètre complet du rôle Médecin. Accent sur la gestion du planning (disponibilités, templates, absences), la gestion des rendez-vous (confirmer, terminer), et l'accès à ses statistiques et avis.

```mermaid
flowchart TD
    Doctor(["👨‍⚕️ Médecin"])

    subgraph SYS["🏥 DoctorConnect — Périmètre Médecin"]

        subgraph G1["🔐 Authentification"]
            D1(["S'inscrire (email + licence requis)"])
            D2(["Attendre la vérification admin"])
            D3(["Se connecter"])
            D4(["Changer son mot de passe"])
            D5(["Se déconnecter"])
        end

        subgraph G2["👤 Profil Professionnel"]
            D6(["Mettre à jour son profil"])
            D7(["Uploader sa photo de profil"])
            D8(["Configurer la durée de consultation"])
            D9(["Configurer ses tarifs"])
            D10(["Activer/désactiver sa disponibilité générale"])
        end

        subgraph G3["📆 Gestion du Planning"]
            D11(["Configurer les disponibilités hebdomadaires"])
            D12(["Appliquer un template de planning"])
            D13(["Ajouter un créneau individuel"])
            D14(["Modifier un créneau"])
            D15(["Supprimer / désactiver un créneau"])
            D16(["Bloquer une plage (vacances/urgence)"])
            D17(["Supprimer une plage bloquée"])
        end

        subgraph G4["📅 Gestion des Rendez-vous"]
            D18(["Voir ses rendez-vous"])
            D19(["Voir le planning journalier"])
            D20(["Confirmer un rendez-vous en attente"])
            D21(["Annuler un rendez-vous"])
            D22(["Marquer un rendez-vous terminé"])
            D23(["Replanifier un rendez-vous"])
            D24(["Ajouter des notes post-consultation"])
        end

        subgraph G5["⭐ Avis & Réputation"]
            D25(["Voir ses avis publics"])
            D26(["Voir ses avis en attente de modération"])
            D27(["Accepter un avis"])
            D28(["Demander la suppression d'un avis"])
        end

        subgraph G6["📊 Statistiques"]
            D29(["Voir ses statistiques globales"])
            D30(["Voir le nombre de RDV par période"])
            D31(["Voir ses revenus"])
            D32(["Voir sa note moyenne"])
        end

        subgraph G7["🔔 Notifications"]
            D33(["Recevoir notifications temps réel (nouveau RDV)"])
            D34(["Configurer les préférences")]
        end
    end

    Doctor --> D1
    Doctor --> D2
    D2 -.->|"<<include>>"| D1
    Doctor --> D3
    Doctor --> D4
    Doctor --> D5

    Doctor --> D6
    D7 -.->|"<<extend>>"| D6
    D8 -.->|"<<extend>>"| D6
    D9 -.->|"<<extend>>"| D6
    D10 -.->|"<<extend>>"| D6

    Doctor --> D11
    D12 -.->|"<<extend>>"| D11
    Doctor --> D13
    Doctor --> D14
    Doctor --> D15
    Doctor --> D16
    Doctor --> D17

    Doctor --> D18
    Doctor --> D19
    Doctor --> D20
    S20 -.->|"<<include>>"| D3
    Doctor --> D21
    Doctor --> D22
    D24 -.->|"<<extend>>"| D22
    Doctor --> D23

    Doctor --> D25
    Doctor --> D26
    D27 -.->|"<<extend>>"| D26
    D28 -.->|"<<extend>>"| D26

    Doctor --> D29
    D30 -.->|"<<include>>"| D29
    D31 -.->|"<<include>>"| D29
    D32 -.->|"<<include>>"| D29

    Doctor --> D33
    Doctor --> D34
```

---

### 3.4 Use Case — Admin

> **Description** : Périmètre complet de l'administrateur. C'est le rôle avec le plus d'accès : vérification des médecins, gestion des comptes utilisateurs (avec anonymisation PII), modération des avis, configuration système, audit trail et export de rapports.

```mermaid
flowchart TD
    Admin(["🔧 Administrateur"])

    subgraph SYS["🏥 DoctorConnect — Périmètre Admin"]

        subgraph G1["🩺 Gestion des Médecins"]
            A1(["Voir les médecins en attente"])
            A2(["Approuver un médecin"])
            A3(["Rejeter un médecin (avec note)"])
            A4(["Créer un compte médecin manuellement"])
            A5(["Supprimer un profil médecin"])
        end

        subgraph G2["👥 Gestion des Utilisateurs"]
            A6(["Rechercher des utilisateurs"])
            A7(["Voir le détail d'un utilisateur"])
            A8(["Activer un compte"])
            A9(["Désactiver un compte (avec raison)"])
            A10(["Supprimer et anonymiser les PII"])
            A11(["Réinitialiser le mot de passe"])
        end

        subgraph G3["⭐ Modération des Avis"]
            A12(["Voir les avis en attente"])
            A13(["Approuver un avis"])
            A14(["Rejeter un avis (avec note)"])
        end

        subgraph G4["📊 Statistiques & Reporting"]
            A15(["Dashboard KPI (médecins, patients, RDV)"])
            A16(["Évolution des RDV dans le temps"])
            A17(["Évolution des revenus"])
            A18(["Stats par spécialité"])
            A19(["Exporter les RDV en CSV"])
            A20(["Exporter les utilisateurs en CSV"])
        end

        subgraph G5["🔍 Audit & Traçabilité"]
            A21(["Consulter les logs d'audit"])
            A22(["Filtrer par utilisateur / action / date"])
            A23(["Voir l'historique d'une entité"])
        end

        subgraph G6["⚙️ Configuration Système"]
            A24(["Consulter les paramètres système"])
            A25(["Modifier les paramètres (bulk)"])
            A26(["Activer/désactiver le mode maintenance"])
        end

        subgraph G7["🏷️ Gestion des Spécialités"]
            A27(["Lister les spécialités"])
            A28(["Créer une spécialité (FR + AR)"])
            A29(["Modifier une spécialité"])
            A30(["Activer/désactiver une spécialité"])
            A31(["Supprimer une spécialité"])
        end

        subgraph G8["🔔 Notifications Manuelles"]
            A32(["Envoyer une notification à un utilisateur"])
        end
    end

    Admin --> A1
    A2 -.->|"<<extend>>"| A1
    A3 -.->|"<<extend>>"| A1
    Admin --> A4
    Admin --> A5

    Admin --> A6
    Admin --> A7
    Admin --> A8
    Admin --> A9
    Admin --> A10
    Admin --> A11

    Admin --> A12
    A13 -.->|"<<extend>>"| A12
    A14 -.->|"<<extend>>"| A12

    Admin --> A15
    A16 -.->|"<<extend>>"| A15
    A17 -.->|"<<extend>>"| A15
    A18 -.->|"<<extend>>"| A15
    Admin --> A19
    Admin --> A20

    Admin --> A21
    A22 -.->|"<<extend>>"| A21
    A23 -.->|"<<extend>>"| A21

    Admin --> A24
    A25 -.->|"<<extend>>"| A24
    A26 -.->|"<<extend>>"| A25

    Admin --> A27
    Admin --> A28
    Admin --> A29
    Admin --> A30
    Admin --> A31

    Admin --> A32
```

---

### 3.5 Use Case — Staff

> **Description** : Le rôle Staff est un sous-ensemble limité du rôle Admin. Il peut gérer les utilisateurs et modérer les avis, mais **n'a pas accès** à la configuration système, aux logs d'audit complets, aux rapports CSV, ni à la vérification des médecins.

```mermaid
flowchart LR
    Staff(["📋 Staff"])
    Admin(["🔧 Admin"])

    subgraph SYS["🏥 DoctorConnect — Périmètre Staff"]

        subgraph G1["👥 Gestion des Utilisateurs"]
            S1(["Rechercher des utilisateurs"])
            S2(["Voir le détail d'un utilisateur"])
            S3(["Activer un compte"))
            S4(["Désactiver un compte"])
        end

        subgraph G2["⭐ Modération des Avis"]
            S5(["Voir les avis en attente"])
            S6(["Approuver un avis"])
            S7(["Rejeter un avis"])
        end

        subgraph G3["🔐 Authentification"]
            S8(["Se connecter"])
            S9(["Changer son mot de passe"])
        end

        subgraph BLOCKED["🚫 Accès Refusé (réservé Admin)"]
            direction TB
            X1(["❌ Configuration système"])
            X2(["❌ Logs d'audit"])
            X3(["❌ Rapports CSV"])
            X4(["❌ Vérification médecins"])
            X5(["❌ Créer/supprimer un médecin"])
            X6(["❌ Supprimer / anonymiser utilisateur"])
            X7(["❌ Notifications manuelles"])
        end
    end

    Staff --> S1
    Staff --> S2
    Staff --> S3
    Staff --> S4
    Staff --> S5
    S6 -.->|"<<extend>>"| S5
    S7 -.->|"<<extend>>"| S5
    Staff --> S8
    Staff --> S9

    Admin -.->|"hérite et étend"| Staff

    style BLOCKED fill:#ffeeee,stroke:#ff8888
    style X1 fill:#ffe0e0
    style X2 fill:#ffe0e0
    style X3 fill:#ffe0e0
    style X4 fill:#ffe0e0
    style X5 fill:#ffe0e0
    style X6 fill:#ffe0e0
    style X7 fill:#ffe0e0
```

---

## Récapitulatif des diagrammes

| # | Diagramme | Éléments couverts |
|---|-----------|-------------------|
| **1.1** | Class — Domain | 11 entités BaseEntity + AuditLog + SystemSetting + relations FK |
| **1.2** | Class — Services | 23 interfaces avec méthodes clés + dépendances entre services |
| **1.3** | Class — Infrastructure | 9 repositories + UoW + services externes (Twilio, SendGrid, Redis, AES) |
| **2.0** | Sequence Global | Parcours complet patient → inscription → RDV → notification → complétion → avis |
| **2.1** | Sequence Login | Bcrypt, JWT HS256, refresh token, stockage mémoire/localStorage |
| **2.2** | Sequence 401 | File d'attente RxJS, single refresh, broadcast Subject, cas d'échec |
| **2.3** | Sequence Doctor Registration | Unicité, transaction atomique User+Doctor, notification admin, vérification admin |
| **2.4** | Sequence OTP Reset | Cooldown 60s, max 5 tentatives, TTL 30min, révocation sessions |
| **2.5** | Sequence Booking | 5 validations en cascade, HasConflict SQL, RowVersion, cache invalidation |
| **2.6** | Sequence Lifecycle | Confirm/Cancel (2h préavis)/Complete avec notifications bipartites |
| **2.7** | Sequence NoShow | Background 15min, grace period 30min, bulk update, fire-and-forget SMS |
| **2.8** | Sequence Schedule | Remplacement atomique planning + ajout plage bloquée + cache invalidation |
| **2.9** | Sequence Slots | Algorithme génération créneau par créneau (isBooked/isBlocked/isPast) |
| **2.10** | Sequence SignalR | WebSocket JWT, groupes par userId, reconnect exponentiel, browser notification |
| **2.11** | Sequence Crypto | AES-256-GCM nonce+tag+ciphertext, base64, vérification tag intégrité |
| **3.1** | Use Case Global | 4 acteurs, ~40 use cases, frontière système, services externes |
| **3.2** | Use Case Patient | 31 use cases + include/extend (search→slots, book→slots, review→detail) |
| **3.3** | Use Case Médecin | 34 use cases + flux vérification obligatoire |
| **3.4** | Use Case Admin | 32 use cases sur 8 domaines fonctionnels |
| **3.5** | Use Case Staff | Sous-ensemble de l'admin avec zones d'accès refusé explicites |

---

*Diagrammes générés à partir de l'analyse du code source DoctorConnect (2026-05-09)*  
*Mermaid.js — Render at: mermaid.live · GitHub · VS Code Mermaid Preview · draw.io*
