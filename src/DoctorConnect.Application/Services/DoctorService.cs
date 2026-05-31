using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Doctors;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Application.Mapping;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Application.Services;

public class DoctorService : IDoctorService
{
    private readonly IUnitOfWork   _uow;
    private readonly ICacheService _cache;
    private readonly ILogger<DoctorService> _logger;

    // ── Cache keys ────────────────────────────────────────────────────────────
    private const string SpecialtiesCacheKey  = "specialties:all";
    private const string DoctorDetailCacheKey = "doctor:{0}:detail";
    private const string HomeStatsCacheKey    = "home:stats";

    // Slot-availability cache: invalidated by every appointment/schedule/block write
    internal static string SlotsCacheKey(Guid doctorId, DateOnly date)
        => $"slots:doctor:{doctorId}:date:{date:yyyy-MM-dd}";

    private static readonly int[] AllowedSlotDurations = [15, 30, 45, 60];

    public DoctorService(IUnitOfWork uow, ICacheService cache, ILogger<DoctorService> logger)
    {
        _uow    = uow;
        _cache  = cache;
        _logger = logger;
    }

    // ── Search ────────────────────────────────────────────────────────────────

    public async Task<PagedResultDto<DoctorSummaryDto>> SearchAsync(
        SearchDoctorsQuery query,
        CancellationToken cancellationToken = default)
    {
        var page     = query.GetValidatedPage();
        var pageSize = query.GetValidatedPageSize();

        // Resolve specialty by name when only a name/code is supplied.
        // SpecialtyId takes precedence if both are present.
        var specialtyId = query.SpecialtyId;
        if (specialtyId is null && !string.IsNullOrWhiteSpace(query.Specialty))
        {
            var term = query.Specialty.Trim();
            var sp   = await _uow.Specialties.FirstOrDefaultAsync(
                s => s.NameFr == term || s.NameAr == term || s.Code == term.ToUpper(),
                cancellationToken);
            specialtyId = sp?.Id;
        }

        // Results with a date filter are time-sensitive (slots change during the day)
        // and must NOT be cached.
        string? cacheKey = query.Date.HasValue
            ? null
            : $"doctors:search:p{page}:ps{pageSize}" +
              $":sp{specialtyId?.ToString() ?? "all"}" +
              $":ct{query.City ?? "all"}" +
              $":nm{query.Name ?? "all"}" +
              $":mr{query.MinRating?.ToString("F1") ?? "all"}" +
              $":sb{(int)query.SortBy}";

        if (cacheKey is not null)
        {
            var cached = await _cache.GetAsync<PagedResultDto<DoctorSummaryDto>>(cacheKey, cancellationToken);
            if (cached is not null) return cached;
        }

        var (items, totalCount) = await _uow.Doctors.SearchAsync(
            searchTerm: query.Name,
            specialtyId: specialtyId,
            city: query.City,
            date: query.Date,
            minRating: query.MinRating,
            latitude: query.Latitude,
            longitude: query.Longitude,
            sortBy: query.SortBy,
            page: page,
            pageSize: pageSize,
            cancellationToken: cancellationToken);

        var result = PagedResultDto<DoctorSummaryDto>.Create(
            items.Select(d => d.ToSummaryDto(query.Latitude, query.Longitude)).ToList(),
            totalCount,
            page,
            pageSize);

        if (cacheKey is not null)
            await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(5), cancellationToken);

        return result;
    }

    // ── Get by ID (public profile + today's slots) ────────────────────────────

    public async Task<DoctorDetailDto> GetByIdAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default)
    {
        // Static profile: cached for 10 minutes (schedule changes infrequently).
        var cacheKey = string.Format(DoctorDetailCacheKey, doctorId);
        var dto = await _cache.GetAsync<DoctorDetailDto>(cacheKey, cancellationToken);

        if (dto is null)
        {
            var doctor = await _uow.Doctors.GetWithUserAsync(doctorId, cancellationToken)
                ?? throw new NotFoundException("Doctor", doctorId);

            dto = doctor.ToDetailDto();
            await _cache.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(10), cancellationToken);
        }

        // Today's slots are time-sensitive — always computed fresh (not cached).
        dto.TodayAvailableSlots = await ComputeTodaySlotsAsync(
            doctorId,
            dto.WorkingHours,
            dto.ConsultationDurationMinutes,
            cancellationToken);

        return dto;
    }

    // ── Specialties ───────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SpecialtyDto>> GetSpecialtiesAsync(
        CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<List<SpecialtyDto>>(SpecialtiesCacheKey, cancellationToken);
        if (cached is not null) return cached;

        var specialties = await _uow.Specialties.FindAsync(s => s.IsActive, cancellationToken);
        var counts      = await _uow.Specialties.GetDoctorCountsBySpecialtyAsync(cancellationToken);

        var dtos = specialties
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.NameFr)
            .Select(s => s.ToDto(counts.GetValueOrDefault(s.Id, 0)))
            .ToList();

        await _cache.SetAsync(SpecialtiesCacheKey, dtos, TimeSpan.FromMinutes(30), cancellationToken);
        return dtos;
    }

    public async Task<HomeStatsDto> GetHomeStatsAsync(CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<HomeStatsDto>(HomeStatsCacheKey, cancellationToken);
        if (cached is not null) return cached;

        var doctorCount    = await _uow.Doctors.CountAsync(d => d.IsVerified, cancellationToken);
        var patientCount   = await _uow.Users.CountAsync(u => u.Role == UserRole.Patient, cancellationToken);
        var specialtyCount = await _uow.Specialties.CountAsync(s => s.IsActive, cancellationToken);

        var dto = new HomeStatsDto
        {
            DoctorCount      = doctorCount,
            PatientCount     = patientCount,
            SpecialtyCount   = specialtyCount,
            GovernorateCount = 24,   // Tunisia has exactly 24 governorates
        };

        await _cache.SetAsync(HomeStatsCacheKey, dto, TimeSpan.FromMinutes(10), cancellationToken);
        return dto;
    }

    // ── Update Profile (Doctor only) ──────────────────────────────────────────

    public async Task<DoctorDetailDto> UpdateProfileAsync(
        Guid doctorId,
        Guid requestingUserId,
        UpdateDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _uow.Doctors.GetByUserIdAsync(requestingUserId, cancellationToken)
            ?? throw new NotFoundException("Doctor", requestingUserId);

        // Ownership: the authenticated user must own this profile
        if (doctor.Id != doctorId)
            throw new ForbiddenException("Vous n'êtes pas autorisé à modifier ce profil.");

        // Validate ConsultationDurationMinutes if provided
        if (request.ConsultationDurationMinutes.HasValue
            && !AllowedSlotDurations.Contains(request.ConsultationDurationMinutes.Value))
        {
            throw new BusinessRuleException(
                $"La durée de consultation doit être l'une de : {string.Join(", ", AllowedSlotDurations)} minutes.");
        }

        // Apply only the fields that were sent (PATCH semantics)
        if (request.Bio                         is not null) doctor.Biography                 = request.Bio;
        if (request.ClinicName                  is not null) doctor.ClinicName                = request.ClinicName;
        if (request.ClinicAddress               is not null) doctor.ClinicAddress             = request.ClinicAddress;
        if (request.City                        is not null) doctor.City                      = request.City;
        if (request.ConsultationFee             is not null) doctor.ConsultationFee           = request.ConsultationFee.Value;
        if (request.ConsultationDurationMinutes is not null) doctor.ConsultationDurationMinutes = request.ConsultationDurationMinutes.Value;
        if (request.IsAvailable                 is not null) doctor.IsAvailable               = request.IsAvailable.Value;
        if (request.YearsOfExperience           is not null) doctor.YearsOfExperience         = request.YearsOfExperience.Value;
        if (request.Latitude                    is not null) doctor.Latitude                  = request.Latitude;
        if (request.Longitude                   is not null) doctor.Longitude                 = request.Longitude;

        doctor.UpdatedBy = requestingUserId.ToString();
        doctor.UpdatedAt = DateTime.UtcNow;

        _uow.Doctors.Update(doctor);
        await _uow.SaveChangesAsync(cancellationToken);

        // Invalidate the cached profile so the next GET returns fresh data
        var cacheKey = string.Format(DoctorDetailCacheKey, doctorId);
        await _cache.RemoveAsync(cacheKey, cancellationToken);

        _logger.LogInformation(
            "Doctor profile updated: DoctorId={DoctorId}, UserId={UserId}",
            doctorId, requestingUserId);

        return await GetByIdAsync(doctorId, cancellationToken);
    }

    // ── Statistics (Doctor only) ──────────────────────────────────────────────

    public async Task<DoctorStatisticsDto> GetStatisticsAsync(
        Guid doctorId,
        Guid requestingUserId,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        var (total, completed, pending, cancelled, revenue) =
            await _uow.Appointments.GetDoctorStatisticsAsync(doctorId, cancellationToken);

        return new DoctorStatisticsDto
        {
            TotalAppointments     = total,
            CompletedAppointments = completed,
            UpcomingAppointments  = pending,
            CancelledAppointments = cancelled,
            TotalRevenue          = revenue,
            AverageRating         = doctor.Rating,
            TotalReviews          = doctor.TotalReviews,
        };
    }

    // ── Add Blocked Time (Doctor only) ────────────────────────────────────────

    public async Task<BlockedTimeDto> AddBlockedTimeAsync(
        Guid doctorId,
        Guid requestingUserId,
        BlockedTimeRequest request,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        if (request.EndUtc <= request.StartUtc)
            throw new BusinessRuleException("La date de fin doit être postérieure à la date de début.");

        // Prevent blocks more than 2 years in the future (guard against mistakes)
        if (request.StartUtc > DateTime.UtcNow.AddYears(2))
            throw new BusinessRuleException("Impossible de bloquer des créneaux plus de 2 ans à l'avance.");

        var blockedTime = new BlockedTime
        {
            DoctorId  = doctorId,
            StartUtc  = request.StartUtc,
            EndUtc    = request.EndUtc,
            Reason    = request.Reason?.Trim(),
            CreatedBy = requestingUserId.ToString(),
        };

        await _uow.BlockedTimes.AddAsync(blockedTime, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        // Invalidate slot cache for every date covered by this block
        await InvalidateSlotsInRangeAsync(doctorId,
            DateOnly.FromDateTime(request.StartUtc),
            DateOnly.FromDateTime(request.EndUtc),
            cancellationToken);

        _logger.LogInformation(
            "Blocked time added for DoctorId={DoctorId}: {Start} → {End}, Reason={Reason}",
            doctorId, request.StartUtc, request.EndUtc, request.Reason ?? "(none)");

        return blockedTime.ToDto();
    }

    // ── Get Blocked Times (Doctor only) ──────────────────────────────────────

    public async Task<IReadOnlyList<BlockedTimeDto>> GetBlockedTimesAsync(
        Guid doctorId,
        Guid requestingUserId,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        var items = await _uow.Doctors.GetBlockedTimesAsync(doctorId, cancellationToken);
        return items.Select(bt => bt.ToDto()).ToList();
    }

    // ── Delete Blocked Time (Doctor only) ─────────────────────────────────────

    public async Task DeleteBlockedTimeAsync(
        Guid doctorId,
        Guid requestingUserId,
        Guid blockedTimeId,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        // Load before deletion so we can invalidate the covered date range
        var bt = await _uow.BlockedTimes.GetByIdAsync(blockedTimeId, cancellationToken);

        var deleted = await _uow.Doctors.DeleteBlockedTimeAsync(doctorId, blockedTimeId, cancellationToken);
        if (!deleted)
            throw new NotFoundException("BlockedTime", blockedTimeId);

        await _uow.SaveChangesAsync(cancellationToken);

        if (bt is not null)
            await InvalidateSlotsInRangeAsync(doctorId,
                DateOnly.FromDateTime(bt.StartUtc),
                DateOnly.FromDateTime(bt.EndUtc),
                cancellationToken);

        _logger.LogInformation(
            "Blocked time deleted: DoctorId={DoctorId}, BlockedTimeId={BlockedTimeId}",
            doctorId, blockedTimeId);
    }

    // ── Get Schedule (public) ─────────────────────────────────────────────────

    public async Task<ScheduleDto> GetScheduleAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        var slots = await _uow.Availabilities.GetByDoctorIdAsync(doctorId, cancellationToken);

        return new ScheduleDto
        {
            DoctorId                    = doctorId,
            ConsultationDurationMinutes = doctor.ConsultationDurationMinutes,
            Slots                       = slots.Select(a => a.ToAvailabilityDto(doctor.ConsultationDurationMinutes)).ToList(),
            LastUpdatedAt               = slots.Count > 0
                                            ? slots.Max(a => a.UpdatedAt ?? a.CreatedAt)
                                            : doctor.UpdatedAt ?? doctor.CreatedAt,
        };
    }

    // ── Set Schedule / full replace (Doctor only) ─────────────────────────────

    public async Task<ScheduleDto> SetScheduleAsync(
        Guid doctorId,
        Guid requestingUserId,
        SetScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        // Parse and validate all slots before touching the database
        var parsedSlots = request.Slots
            .Select(s => new DoctorAvailability
            {
                DoctorId   = doctorId,
                DayOfWeek  = (DayOfWeek)s.DayOfWeek,
                StartTime  = TimeOnly.Parse(s.StartTime),
                EndTime    = TimeOnly.Parse(s.EndTime),
                IsActive   = true,
                CreatedBy  = requestingUserId.ToString(),
            })
            .ToList();

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            await _uow.Availabilities.BulkReplaceAsync(doctorId, parsedSlots, ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        // Invalidate cached doctor profile so WorkingHours reflects new schedule
        await _cache.RemoveAsync(string.Format(DoctorDetailCacheKey, doctorId), cancellationToken);
        // Invalidate all slot caches for the next 30 days
        await InvalidateSlotsForNextDaysAsync(doctorId, 30, cancellationToken);

        _logger.LogInformation(
            "Schedule replaced for DoctorId={DoctorId} by UserId={UserId}: {Count} slot(s)",
            doctorId, requestingUserId, parsedSlots.Count);

        return await GetScheduleAsync(doctorId, cancellationToken);
    }

    // ── Apply schedule template (Doctor only) ─────────────────────────────────

    public async Task<ScheduleDto> ApplyTemplateAsync(
        Guid doctorId,
        Guid requestingUserId,
        ApplyTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        var template = (ScheduleTemplate)request.Template;
        var slots    = BuildTemplateSlots(doctorId, requestingUserId, template);

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            await _uow.Availabilities.BulkReplaceAsync(doctorId, slots, ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        await _cache.RemoveAsync(string.Format(DoctorDetailCacheKey, doctorId), cancellationToken);
        //await InvalidateSlotsForNextDaysAsync(doctorId, 30, cancellationToken);

        _logger.LogInformation(
            "Schedule template '{Template}' applied for DoctorId={DoctorId} by UserId={UserId}",
            template, doctorId, requestingUserId);

        return await GetScheduleAsync(doctorId, cancellationToken);
    }

    private static List<DoctorAvailability> BuildTemplateSlots(
        Guid doctorId, Guid requestingUserId, ScheduleTemplate template)
    {
        var by = requestingUserId.ToString();

        DoctorAvailability Slot(DayOfWeek day, string start, string end) => new()
        {
            DoctorId  = doctorId,
            DayOfWeek = day,
            StartTime = TimeOnly.Parse(start),
            EndTime   = TimeOnly.Parse(end),
            IsActive  = true,
            CreatedBy = by,
        };

        DayOfWeek[] weekdays   = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
        DayOfWeek[] weekends   = [DayOfWeek.Saturday, DayOfWeek.Sunday];
        DayOfWeek[] monToSat   = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday];

        return template switch
        {
            ScheduleTemplate.StandardWorkweek =>
                weekdays.Select(d => Slot(d, "08:00", "17:00")).ToList(),

            ScheduleTemplate.SplitShift =>
                weekdays.SelectMany(d => new[] { Slot(d, "08:00", "12:00"), Slot(d, "14:00", "18:00") }).ToList(),

            ScheduleTemplate.WeekendClinic =>
                weekends.Select(d => Slot(d, "09:00", "13:00")).ToList(),

            ScheduleTemplate.MorningOnly =>
                monToSat.Select(d => Slot(d, "08:00", "12:00")).ToList(),

            ScheduleTemplate.EveningOnly =>
                weekdays.Select(d => Slot(d, "17:00", "21:00")).ToList(),

            _ => throw new BusinessRuleException($"Modèle de planning inconnu : {(int)template}."),
        };
    }

    // ── Add single slot (Doctor only) ─────────────────────────────────────────

    public async Task<DoctorAvailabilityDto> AddSlotAsync(
        Guid doctorId,
        Guid requestingUserId,
        ScheduleSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        var day   = (DayOfWeek)request.DayOfWeek;
        var start = TimeOnly.Parse(request.StartTime);
        var end   = TimeOnly.Parse(request.EndTime);

        if (await _uow.Availabilities.HasOverlapAsync(doctorId, day, start, end, cancellationToken: cancellationToken))
            throw new ConflictException(
                $"Un créneau existant chevauche {request.StartTime}–{request.EndTime} le {day}.");

        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        var slot = new DoctorAvailability
        {
            DoctorId  = doctorId,
            DayOfWeek = day,
            StartTime = start,
            EndTime   = end,
            IsActive  = true,
            CreatedBy = requestingUserId.ToString(),
        };

        await _uow.Availabilities.AddAsync(slot, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await _cache.RemoveAsync(string.Format(DoctorDetailCacheKey, doctorId), cancellationToken);
        await InvalidateSlotsForNextDaysAsync(doctorId, 30, cancellationToken);

        _logger.LogInformation(
            "Availability slot added: DoctorId={DoctorId}, {Day} {Start}–{End}",
            doctorId, day, start, end);

        return slot.ToAvailabilityDto(doctor.ConsultationDurationMinutes);
    }

    // ── Update single slot (Doctor only) ──────────────────────────────────────

    public async Task<DoctorAvailabilityDto> UpdateSlotAsync(
        Guid doctorId,
        Guid requestingUserId,
        Guid slotId,
        ScheduleSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        var slot = await _uow.Availabilities.GetByIdForDoctorAsync(slotId, doctorId, cancellationToken)
            ?? throw new NotFoundException("AvailabilitySlot", slotId);

        var day   = (DayOfWeek)request.DayOfWeek;
        var start = TimeOnly.Parse(request.StartTime);
        var end   = TimeOnly.Parse(request.EndTime);

        if (await _uow.Availabilities.HasOverlapAsync(doctorId, day, start, end, excludeId: slotId, cancellationToken: cancellationToken))
            throw new ConflictException(
                $"Un créneau existant chevauche {request.StartTime}–{request.EndTime} le {day}.");

        slot.DayOfWeek  = day;
        slot.StartTime  = start;
        slot.EndTime    = end;
        slot.UpdatedBy  = requestingUserId.ToString();

        _uow.Availabilities.Update(slot);
        await _uow.SaveChangesAsync(cancellationToken);

        await _cache.RemoveAsync(string.Format(DoctorDetailCacheKey, doctorId), cancellationToken);
        await InvalidateSlotsForNextDaysAsync(doctorId, 30, cancellationToken);

        _logger.LogInformation(
            "Availability slot updated: SlotId={SlotId}, DoctorId={DoctorId}, {Day} {Start}–{End}",
            slotId, doctorId, day, start, end);

        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        return slot.ToAvailabilityDto(doctor.ConsultationDurationMinutes);
    }

    // ── Delete single slot (Doctor only) ──────────────────────────────────────

    public async Task DeleteSlotAsync(
        Guid doctorId,
        Guid requestingUserId,
        Guid slotId,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        var slot = await _uow.Availabilities.GetByIdForDoctorAsync(slotId, doctorId, cancellationToken)
            ?? throw new NotFoundException("AvailabilitySlot", slotId);

        _uow.Availabilities.Remove(slot);   // soft-delete via GenericRepository
        await _uow.SaveChangesAsync(cancellationToken);

        await _cache.RemoveAsync(string.Format(DoctorDetailCacheKey, doctorId), cancellationToken);
        await InvalidateSlotsForNextDaysAsync(doctorId, 30, cancellationToken);

        _logger.LogInformation(
            "Availability slot deleted: SlotId={SlotId}, DoctorId={DoctorId}",
            slotId, doctorId);
    }

    // ── Toggle slot active/inactive (Doctor only) ─────────────────────────────

    public async Task<DoctorAvailabilityDto> ToggleSlotAsync(
        Guid doctorId,
        Guid requestingUserId,
        Guid slotId,
        CancellationToken cancellationToken = default)
    {
        await AssertOwnershipAsync(doctorId, requestingUserId, cancellationToken);

        var slot = await _uow.Availabilities.GetByIdForDoctorAsync(slotId, doctorId, cancellationToken)
            ?? throw new NotFoundException("AvailabilitySlot", slotId);

        slot.IsActive  = !slot.IsActive;
        slot.UpdatedBy = requestingUserId.ToString();

        _uow.Availabilities.Update(slot);
        await _uow.SaveChangesAsync(cancellationToken);

        await _cache.RemoveAsync(string.Format(DoctorDetailCacheKey, doctorId), cancellationToken);
        await InvalidateSlotsForNextDaysAsync(doctorId, 30, cancellationToken);

        _logger.LogInformation(
            "Availability slot toggled: SlotId={SlotId}, DoctorId={DoctorId}, IsActive={IsActive}",
            slotId, doctorId, slot.IsActive);

        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        return slot.ToAvailabilityDto(doctor.ConsultationDurationMinutes);
    }

    // ── Get available slots for a date (public) ───────────────────────────────

    public async Task<IReadOnlyList<TimeSlotDto>> GetAvailableSlotsAsync(
        Guid doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        // Date cannot be in the past
        if (date < DateOnly.FromDateTime(DateTime.UtcNow))
            return [];

        // Serve from cache when available (2-min TTL — short because bookings happen frequently)
        var cacheKey = SlotsCacheKey(doctorId, date);
        var cached   = await _cache.GetAsync<List<TimeSlotDto>>(cacheKey, cancellationToken);
        if (cached is not null) return cached;

        // Fetch active availability windows for this day-of-week
        var dayOfWeek    = date.DayOfWeek;
        var allSlots     = await _uow.Availabilities.GetByDoctorIdAsync(doctorId, cancellationToken);
        var dayWindows   = allSlots
            .Where(a => a.DayOfWeek == dayOfWeek && a.IsActive)
            .OrderBy(a => a.StartTime)
            .ToList();

        if (dayWindows.Count == 0) return [];

        // Existing appointments for this date
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd   = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var appointments = await _uow.Appointments.GetByDoctorIdAsync(
            doctorId, date.ToDateTime(TimeOnly.MinValue), cancellationToken);
        var bookedStartTimes = appointments.Select(a => a.StartTime).ToHashSet();

        // Blocked ranges overlapping this date
        var blockedRanges = await _uow.BlockedTimes.FindAsync(
            bt => bt.DoctorId == doctorId
               && bt.StartUtc < dayEnd
               && bt.EndUtc   > dayStart,
            cancellationToken);

        var duration = doctor.ConsultationDurationMinutes > 0 ? doctor.ConsultationDurationMinutes : 30;
        var nowUtc   = DateTime.UtcNow;
        var slots    = new List<TimeSlotDto>();

        foreach (var window in dayWindows)
        {
            var current = window.StartTime;

            while (current.AddMinutes(duration) <= window.EndTime)
            {
                var slotEnd   = current.AddMinutes(duration);
                var slotStart = date.ToDateTime(current);
                var slotEndDt = date.ToDateTime(slotEnd);

                var isBooked  = bookedStartTimes.Contains(current);
                var isBlocked = blockedRanges.Any(bt => bt.StartUtc < slotEndDt && bt.EndUtc > slotStart);
                var isPast    = slotStart < nowUtc;

                slots.Add(new TimeSlotDto
                {
                    StartTime   = current.ToString("HH:mm"),
                    EndTime     = slotEnd.ToString("HH:mm"),
                    IsAvailable = !isBooked && !isBlocked && !isPast,
                    IsBooked    = isBooked,
                    IsBlocked   = isBlocked,
                    IsPast      = isPast,
                });

                current = slotEnd;
            }
        }

        await _cache.SetAsync(cacheKey, slots, TimeSpan.FromMinutes(2), cancellationToken);
        return slots;
    }

    // ── Get available slots for a date range (public) ────────────────────────

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<TimeSlotDto>>> GetAvailableSlotsRangeAsync(
        Guid doctorId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        _ = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        // Cap range at 30 days to prevent abuse
        var capped = to > from.AddDays(30) ? from.AddDays(30) : to;

        var result = new Dictionary<string, IReadOnlyList<TimeSlotDto>>();
        for (var d = from; d <= capped; d = d.AddDays(1))
        {
            var slots = await GetAvailableSlotsAsync(doctorId, d, cancellationToken);
            result[d.ToString("yyyy-MM-dd")] = slots;
        }
        return result;
    }

    // ── Get own profile (Doctor only) ─────────────────────────────────────────

    public async Task<DoctorDetailDto> GetMyProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _uow.Doctors.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Doctor", userId);

        return await GetByIdAsync(doctor.Id, cancellationToken);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    // ── Slot cache invalidation helpers ──────────────────────────────────────

    private async Task InvalidateSlotsForDateAsync(Guid doctorId, DateOnly date,
        CancellationToken cancellationToken = default)
        => await _cache.RemoveAsync(SlotsCacheKey(doctorId, date), cancellationToken);

    private async Task InvalidateSlotsForNextDaysAsync(Guid doctorId, int days = 30,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        for (var i = 0; i < days; i++)
            await _cache.RemoveAsync(SlotsCacheKey(doctorId, today.AddDays(i)), cancellationToken);
    }

    private async Task InvalidateSlotsInRangeAsync(Guid doctorId, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var today  = DateOnly.FromDateTime(DateTime.UtcNow);
        var start  = from < today ? today : from;
        var cutoff = start.AddDays(30);
        var end    = to > cutoff ? cutoff : to;
        for (var d = start; d <= end; d = d.AddDays(1))
            await _cache.RemoveAsync(SlotsCacheKey(doctorId, d), cancellationToken);
    }

    /// <summary>
    /// Verifies that the requesting user owns the given doctor profile.
    /// Throws <see cref="UnauthorizedException"/> if not.
    /// </summary>
    private async Task AssertOwnershipAsync(
        Guid doctorId,
        Guid requestingUserId,
        CancellationToken cancellationToken)
    {
        var doctor = await _uow.Doctors.GetByUserIdAsync(requestingUserId, cancellationToken)
            ?? throw new NotFoundException("Doctor", requestingUserId);

        if (doctor.Id != doctorId)
            throw new ForbiddenException("Vous n'êtes pas autorisé à accéder à ce profil.");
    }

    /// <summary>
    /// Generates time slots for today from the doctor's weekly schedule,
    /// marking each slot as available or not based on existing appointments
    /// and any active blocked-time ranges.
    /// </summary>
    private async Task<IReadOnlyList<TimeSlotDto>> ComputeTodaySlotsAsync(
        Guid doctorId,
        IReadOnlyList<DoctorAvailabilityDto> workingHours,
        int slotDurationMinutes,
        CancellationToken cancellationToken)
    {
        var todayUtc  = DateTime.UtcNow;
        var todayDate = DateOnly.FromDateTime(todayUtc);
        var todayDow  = (int)todayUtc.DayOfWeek;

        // Get today's working schedule (may be empty if doctor doesn't work today)
        var todaySchedule = workingHours
            .Where(w => w.DayOfWeek == todayDow && w.IsActive)
            .ToList();

        if (todaySchedule.Count == 0) return [];

        // Booked slots: appointments already confirmed/pending for today
        var todayAppointments = await _uow.Appointments
            .GetByDoctorIdAsync(doctorId, todayUtc, cancellationToken);
        var bookedStartTimes = todayAppointments
            .Select(a => a.StartTime)
            .ToHashSet();

        // Blocked ranges that overlap with today
        var blockedTimes = await _uow.BlockedTimes.FindAsync(
            bt => bt.DoctorId == doctorId
               && bt.StartUtc < todayDate.AddDays(1).ToDateTime(TimeOnly.MinValue)
               && bt.EndUtc   > todayDate.ToDateTime(TimeOnly.MinValue),
            cancellationToken);

        var slots = new List<TimeSlotDto>();
        var duration = slotDurationMinutes > 0 ? slotDurationMinutes : 30;

        foreach (var window in todaySchedule)
        {
            var windowStart = TimeOnly.Parse(window.StartTime);
            var windowEnd   = TimeOnly.Parse(window.EndTime);
            var current     = windowStart;

            while (current.AddMinutes(duration) <= windowEnd)
            {
                var slotEnd = current.AddMinutes(duration);

                // Convert today's slot to UTC DateTime for blocked-time comparison
                var slotStartDt = todayDate.ToDateTime(current);
                var slotEndDt   = todayDate.ToDateTime(slotEnd);

                var isBooked  = bookedStartTimes.Contains(current);
                var isBlocked = blockedTimes.Any(bt =>
                    bt.StartUtc < slotEndDt && bt.EndUtc > slotStartDt);
                // Also skip slots that are already in the past
                var isPast = slotStartDt < todayUtc;

                slots.Add(new TimeSlotDto
                {
                    StartTime   = current.ToString("HH:mm"),
                    EndTime     = slotEnd.ToString("HH:mm"),
                    IsAvailable = !isBooked && !isBlocked && !isPast,
                    IsBooked    = isBooked,
                    IsBlocked   = isBlocked,
                    IsPast      = isPast,
                });

                current = slotEnd;
            }
        }

        return slots;
    }

    public async Task DeleteDoctorAsync(Guid doctorId, CancellationToken cancellationToken = default)
    {
        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        _uow.Doctors.Remove(doctor);
        await _uow.SaveChangesAsync(cancellationToken);
        await _cache.RemoveAsync(string.Format(DoctorDetailCacheKey, doctorId));

        _logger.LogInformation("Doctor {DoctorId} soft-deleted", doctorId);
    }
}
