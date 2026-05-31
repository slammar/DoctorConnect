using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Specialties;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Application.Services;

public class SpecialtyService : ISpecialtyService
{
    private readonly IUnitOfWork            _uow;
    private readonly ICacheService          _cache;
    private readonly ILogger<SpecialtyService> _logger;

    // Same key invalidated by DoctorService.GetSpecialtiesAsync() — keep in sync.
    private const string PublicCacheKey  = "specialties:all";

    public SpecialtyService(
        IUnitOfWork uow,
        ICacheService cache,
        ILogger<SpecialtyService> logger)
    {
        _uow    = uow;
        _cache  = cache;
        _logger = logger;
    }

    // ── GetAll (admin) ────────────────────────────────────────────────────────

    public async Task<PagedResultDto<SpecialtyAdminDto>> GetAllAsync(
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page     = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        try
        {
            var (items, total) = await _uow.Specialties.GetPagedAsync(
                includeInactive, page, pageSize, cancellationToken);

            var dtos = await ToAdminDtosAsync(items, cancellationToken);

            return PagedResultDto<SpecialtyAdminDto>.Create(dtos, total, page, pageSize);
        }
        catch (Exception ex) when (ex is not DomainException)
        {
            _logger.LogError(ex, "Error fetching specialty list (includeInactive={Flag})", includeInactive);
            throw;
        }
    }

    // ── GetById (admin) ───────────────────────────────────────────────────────

    public async Task<SpecialtyAdminDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var specialty = await _uow.Specialties.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Specialty", id);

        var doctorCount = await _uow.Doctors.CountAsync(
            d => d.SpecialtyId == id, cancellationToken);

        return ToAdminDto(specialty, doctorCount);
    }

    // ── Create ────────────────────────────────────────────────────────────────

    public async Task<SpecialtyAdminDto> CreateAsync(
        CreateSpecialtyRequest request,
        Guid createdBy,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.ToUpper().Trim();

        if (await _uow.Specialties.IsCodeTakenAsync(code, cancellationToken: cancellationToken))
            throw new ConflictException($"Une spécialité avec le code '{code}' existe déjà.");

        var specialty = new Specialty
        {
            Code         = code,
            NameFr       = request.NameFr.Trim(),
            NameAr       = request.NameAr.Trim(),
            IconUrl      = request.IconUrl?.Trim(),
            DisplayOrder = request.DisplayOrder,
            IsActive     = true,
            CreatedBy    = createdBy.ToString(),
        };

        await _uow.Specialties.AddAsync(specialty, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await InvalidatePublicCacheAsync(cancellationToken);

        _logger.LogInformation(
            "Specialty created: {Code} ({NameFr}) by AdminId={AdminId}",
            specialty.Code, specialty.NameFr, createdBy);

        return ToAdminDto(specialty, doctorCount: 0);
    }

    // ── Update ────────────────────────────────────────────────────────────────

    public async Task<SpecialtyAdminDto> UpdateAsync(
        Guid id,
        UpdateSpecialtyRequest request,
        Guid updatedBy,
        CancellationToken cancellationToken = default)
    {
        var specialty = await _uow.Specialties.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Specialty", id);

        // Apply only provided fields (PATCH semantics)
        if (request.NameFr       is not null) specialty.NameFr       = request.NameFr.Trim();
        if (request.NameAr       is not null) specialty.NameAr       = request.NameAr.Trim();
        if (request.IconUrl      is not null) specialty.IconUrl      = request.IconUrl.Trim();
        if (request.DisplayOrder is not null) specialty.DisplayOrder = request.DisplayOrder.Value;
        if (request.IsActive     is not null) specialty.IsActive     = request.IsActive.Value;

        specialty.UpdatedBy = updatedBy.ToString();
        specialty.UpdatedAt = DateTime.UtcNow;

        _uow.Specialties.Update(specialty);
        await _uow.SaveChangesAsync(cancellationToken);

        await InvalidatePublicCacheAsync(cancellationToken);

        _logger.LogInformation(
            "Specialty updated: {Code} (Id={Id}) by AdminId={AdminId}",
            specialty.Code, id, updatedBy);

        var doctorCount = await _uow.Doctors.CountAsync(
            d => d.SpecialtyId == id, cancellationToken);

        return ToAdminDto(specialty, doctorCount);
    }

    // ── Toggle active ─────────────────────────────────────────────────────────

    public async Task<SpecialtyAdminDto> ToggleActiveAsync(
        Guid id,
        Guid updatedBy,
        CancellationToken cancellationToken = default)
    {
        var specialty = await _uow.Specialties.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Specialty", id);

        specialty.IsActive  = !specialty.IsActive;
        specialty.UpdatedBy = updatedBy.ToString();
        specialty.UpdatedAt = DateTime.UtcNow;

        _uow.Specialties.Update(specialty);
        await _uow.SaveChangesAsync(cancellationToken);

        await InvalidatePublicCacheAsync(cancellationToken);

        _logger.LogInformation(
            "Specialty {Code} (Id={Id}) IsActive → {Flag} by AdminId={AdminId}",
            specialty.Code, id, specialty.IsActive, updatedBy);

        var doctorCount = await _uow.Doctors.CountAsync(
            d => d.SpecialtyId == id, cancellationToken);

        return ToAdminDto(specialty, doctorCount);
    }

    // ── Delete (soft) ─────────────────────────────────────────────────────────

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var specialty = await _uow.Specialties.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Specialty", id);

        // Guard: refuse deletion when verified doctors are still associated
        var activeDoctorCount = await _uow.Doctors.CountAsync(
            d => d.SpecialtyId == id && d.IsVerified, cancellationToken);

        if (activeDoctorCount > 0)
            throw new BusinessRuleException(
                $"Impossible de supprimer la spécialité '{specialty.NameFr}' : " +
                $"{activeDoctorCount} médecin(s) vérifié(s) y sont encore rattaché(s). " +
                "Réaffectez ou désactivez ces médecins avant de procéder.");

        _uow.Specialties.Remove(specialty); // soft delete via GenericRepository
        await _uow.SaveChangesAsync(cancellationToken);

        await InvalidatePublicCacheAsync(cancellationToken);

        _logger.LogWarning(
            "Specialty soft-deleted: {Code} (Id={Id}). Active doctors at deletion: {Count}",
            specialty.Code, id, activeDoctorCount);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task<IReadOnlyList<SpecialtyAdminDto>> ToAdminDtosAsync(
        IReadOnlyList<Specialty> specialties,
        CancellationToken cancellationToken)
    {
        // Batch: load all doctor counts for the page in one query
        var ids = specialties.Select(s => s.Id).ToList();

        var countsBySpecialty = specialties
            .ToDictionary(s => s.Id, _ => 0);

        foreach (var id in ids)
        {
            countsBySpecialty[id] = await _uow.Doctors.CountAsync(
                d => d.SpecialtyId == id, cancellationToken);
        }

        return specialties
            .Select(s => ToAdminDto(s, countsBySpecialty[s.Id]))
            .ToList();
    }

    private static SpecialtyAdminDto ToAdminDto(Specialty s, int doctorCount) => new()
    {
        Id           = s.Id,
        Code         = s.Code,
        NameFr       = s.NameFr,
        NameAr       = s.NameAr,
        IconUrl      = s.IconUrl,
        IsActive     = s.IsActive,
        DisplayOrder = s.DisplayOrder,
        DoctorCount  = doctorCount,
        CreatedAt    = s.CreatedAt,
        UpdatedAt    = s.UpdatedAt,
    };

    private async Task InvalidatePublicCacheAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _cache.RemoveAsync(PublicCacheKey, cancellationToken);
        }
        catch (Exception ex)
        {
            // Cache invalidation failure must not fail the write operation
            _logger.LogWarning(ex,
                "Failed to invalidate specialty public cache key '{Key}'", PublicCacheKey);
        }
    }
}
