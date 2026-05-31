using DoctorConnect.Application.DTOs.Admin;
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

public class AdminService : IAdminService
{
    private readonly IUnitOfWork       _uow;
    private readonly ISmsService       _sms;
    private readonly IPasswordHasher   _hasher;
    private readonly ILogger<AdminService> _logger;

    public AdminService(IUnitOfWork uow, ISmsService sms, IPasswordHasher hasher, ILogger<AdminService> logger)
    {
        _uow    = uow;
        _sms    = sms;
        _hasher = hasher;
        _logger = logger;
    }

    public async Task<DoctorDetailDto> CreateDoctorAsync(
        AdminCreateDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _uow.Users.IsEmailTakenAsync(email, cancellationToken))
            throw new ConflictException("Un compte avec cet email existe déjà.");

        if (await _uow.Doctors.IsLicenseNumberTakenAsync(request.LicenseNumber.Trim(), cancellationToken))
            throw new ConflictException("Un médecin avec ce numéro de licence est déjà enregistré.");

        var specialty = await _uow.Specialties.GetByIdAsync(request.SpecialtyId, cancellationToken)
            ?? throw new NotFoundException("Specialty", request.SpecialtyId);

        Doctor doctor = null!;

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            var user = new User
            {
                Email                  = email,
                PasswordHash           = _hasher.Hash(request.Password),
                FirstName              = request.FirstName.Trim(),
                LastName               = request.LastName.Trim(),
                PhoneNumber            = request.PhoneNumber?.Trim(),
                Role                   = UserRole.Doctor,
                Gender                 = request.Gender,
                IsActive               = true,
                IsEmailVerified        = false,
            };

            await _uow.Users.AddAsync(user, ct);
            await _uow.SaveChangesAsync(ct);

            doctor = new Doctor
            {
                UserId                     = user.Id,
                SpecialtyId                = request.SpecialtyId,
                LicenseNumber              = request.LicenseNumber.Trim(),
                Biography                  = request.Bio?.Trim(),
                ClinicName                 = request.ClinicName?.Trim(),
                ClinicAddress              = request.ClinicAddress?.Trim(),
                City                       = request.City?.Trim(),
                ConsultationFee            = request.ConsultationFee,
                ConsultationDurationMinutes= request.ConsultationDurationMinutes,
                YearsOfExperience          = request.YearsOfExperience,
                IsAvailable                = request.IsAvailable,
                IsVerified                 = false,
                Latitude                   = request.Latitude,
                Longitude                  = request.Longitude,
            };

            await _uow.Doctors.AddAsync(doctor, ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        // Reload with full navigation for mapping
        var created = await _uow.Doctors.GetWithUserAsync(doctor.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to reload created doctor.");

        _logger.LogInformation("Admin created doctor {DoctorId} ({Email})", doctor.Id, email);

        return created.ToDetailDto();
    }

    public async Task<PagedResultDto<PendingDoctorDto>> GetPendingDoctorsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        page     = Math.Max(1, page);

        var (doctors, total) = await _uow.Doctors.GetPendingAsync(page, pageSize, cancellationToken);

        var items = doctors.Select(d => new PendingDoctorDto
        {
            DoctorId      = d.Id,
            UserId        = d.UserId,
            FullName      = d.User.FullName,
            Email         = d.User.Email ?? string.Empty,
            PhoneNumber   = d.User.PhoneNumber,
            LicenseNumber = d.LicenseNumber,
            SpecialtyFr   = d.Specialty?.NameFr ?? string.Empty,
            ClinicName    = d.ClinicName ?? string.Empty,
            City          = d.City,
            Biography     = d.Biography,
            RegisteredAt  = d.CreatedAt,
        }).ToList();

        return PagedResultDto<PendingDoctorDto>.Create(items, total, page, pageSize);
    }

    public async Task VerifyDoctorAsync(
        Guid doctorId,
        VerifyDoctorRequest request,
        Guid adminUserId,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _uow.Doctors.GetWithUserAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        var now = DateTime.UtcNow;

        if (request.Approve)
        {
            doctor.IsVerified  = true;
            doctor.IsAvailable = true;
            doctor.VerifiedAt  = now;
            doctor.UpdatedBy   = adminUserId.ToString();
            doctor.UpdatedAt   = now;
            _uow.Doctors.Update(doctor);

            _logger.LogInformation(
                "Admin {AdminId} approved doctor {DoctorId} ({Name})",
                adminUserId, doctorId, doctor.User.FullName);
        }
        else
        {
            // Rejection: deactivate the user account and store the reason
            if (string.IsNullOrWhiteSpace(request.Note))
                throw new BusinessRuleException("A rejection reason (Note) is required.");

            doctor.RejectionNote  = request.Note.Trim();
            doctor.VerifiedAt     = now;
            doctor.UpdatedBy      = adminUserId.ToString();
            doctor.UpdatedAt      = now;
            _uow.Doctors.Update(doctor);

            doctor.User.IsActive  = false;
            doctor.User.UpdatedBy = adminUserId.ToString();
            doctor.User.UpdatedAt = now;
            _uow.Users.Update(doctor.User);

            _logger.LogInformation(
                "Admin {AdminId} rejected doctor {DoctorId} ({Name}). Reason: {Note}",
                adminUserId, doctorId, doctor.User.FullName, request.Note);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        // Fire-and-forget SMS notification to the doctor
        if (doctor.User.PhoneNumber is not null)
            _ = SendVerificationSmsAsync(doctor.User.PhoneNumber, doctor.User.FullName, request);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task SendVerificationSmsAsync(string phone, string fullName, VerifyDoctorRequest request)
    {
        try
        {
            string message;
            if (request.Approve)
            {
                message = $"[DoctorConnect] Félicitations Dr. {fullName} ! " +
                          $"Votre compte médecin a été vérifié et activé. " +
                          $"Vous pouvez dès maintenant recevoir des rendez-vous.";
            }
            else
            {
                message = $"[DoctorConnect] Dr. {fullName}, votre demande d'inscription a été refusée. " +
                          $"Motif : {request.Note} " +
                          $"Pour contester cette décision, contactez-nous à support@doctorconnect.tn.";
            }

            await _sms.SendAsync(phone, message);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Verification notification SMS failed for {Phone} — non-critical", phone);
        }
    }
}
