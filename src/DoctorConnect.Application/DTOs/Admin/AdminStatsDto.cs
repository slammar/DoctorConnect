using System.ComponentModel.DataAnnotations;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.DTOs.Admin;

// ── Dashboard stats ───────────────────────────────────────────────────────────

public sealed class StatCard
{
    public long    Value         { get; init; }
    public long    Change        { get; init; }
    public decimal ChangePercent { get; init; }
}

public sealed class DataPoint
{
    public string  Label { get; init; } = null!;
    public decimal Value { get; init; }
}

public sealed class SpecialtyStatDto
{
    public string  SpecialtyName     { get; init; } = null!;
    public int     AppointmentCount  { get; init; }
    public decimal AverageFee        { get; init; }
}

public sealed class DoctorRankDto
{
    public Guid    DoctorId          { get; init; }
    public string  FullName          { get; init; } = null!;
    public string  Specialty         { get; init; } = null!;
    public decimal AverageRating     { get; init; }
    public int     AppointmentCount  { get; init; }
    public decimal Revenue           { get; init; }
}

public sealed class AdminDashboardStatsDto
{
    public StatCard  TotalDoctors           { get; init; } = new();
    public StatCard  VerifiedDoctors        { get; init; } = new();
    public StatCard  PendingDoctors         { get; init; } = new();
    public StatCard  TotalPatients          { get; init; } = new();
    public StatCard  TotalAppointments      { get; init; } = new();
    public StatCard  AppointmentsThisMonth  { get; init; } = new();
    public StatCard  RevenueThisMonth       { get; init; } = new();
    public decimal   ConfirmationRate       { get; init; }
    public decimal   NoShowRate             { get; init; }
    public decimal   CancellationRate       { get; init; }
    public IReadOnlyList<DataPoint>      AppointmentsOverTime { get; init; } = [];
    public IReadOnlyList<DataPoint>      RevenueOverTime      { get; init; } = [];
    public IReadOnlyList<SpecialtyStatDto> TopSpecialties     { get; init; } = [];
    public IReadOnlyList<DoctorRankDto>  TopDoctors           { get; init; } = [];
}

// ── User management ───────────────────────────────────────────────────────────

public sealed class AdminUserDto
{
    public Guid     Id             { get; init; }
    public string   FullName       { get; init; } = null!;
    public string?  Email          { get; init; }
    public string?  PhoneNumber    { get; init; }
    public string   Role           { get; init; } = null!;
    public bool     IsActive       { get; init; }
    public bool     IsEmailVerified { get; init; }
    public DateTime CreatedAt      { get; init; }
    public DateTime? UpdatedAt     { get; init; }
    public int      AppointmentCount { get; init; }
}

public sealed class UserSearchQuery
{
    public string?  Search   { get; init; }
    public string?  Role     { get; init; }
    public bool?    IsActive { get; init; }
    public int      Page     { get; init; } = 1;
    public int      PageSize { get; init; } = 20;
}

public sealed class DeactivateUserRequest
{
    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

// ── Audit log ─────────────────────────────────────────────────────────────────

public sealed class AuditLogDto
{
    public Guid     Id            { get; init; }
    public DateTime Timestamp     { get; init; }
    public Guid?    UserId        { get; init; }
    public string?  UserEmail     { get; init; }
    public string?  UserRole      { get; init; }
    public string   Action        { get; init; } = null!;
    public string   EntityType    { get; init; } = null!;
    public string?  EntityId      { get; init; }
    public string?  OldValue      { get; init; }
    public string?  NewValue      { get; init; }
    public string?  IpAddress     { get; init; }
    public string?  CorrelationId { get; init; }
    public bool     IsSuccess     { get; init; }
    public string?  ErrorMessage  { get; init; }
}

public sealed class AuditLogQuery
{
    public Guid?    UserId     { get; init; }
    public string?  EntityType { get; init; }
    public string?  Action     { get; init; }
    public DateTime? From      { get; init; }
    public DateTime? To        { get; init; }
    public int      Page       { get; init; } = 1;
    public int      PageSize   { get; init; } = 50;
}

// ── Config bulk update ────────────────────────────────────────────────────────

public sealed class BulkSettingUpdate
{
    [Required, MaxLength(200)]
    public string  Key   { get; set; } = string.Empty;
    public string? Value { get; set; }
}
