using System.Text.Json;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Patients;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Application.Services;

public class PatientService : IPatientService
{
    private readonly IUnitOfWork            _uow;
    private readonly IStorageService        _storage;
    private readonly IDataProtectionService _protection;
    private readonly ILogger<PatientService> _logger;

    private static readonly string[] AllowedDocumentMimes =
        ["application/pdf", "image/jpeg", "image/png"];

    public PatientService(
        IUnitOfWork uow,
        IStorageService storage,
        IDataProtectionService protection,
        ILogger<PatientService> logger)
    {
        _uow        = uow;
        _storage    = storage;
        _protection = protection;
        _logger     = logger;
    }

    // ── Profile ───────────────────────────────────────────────────────────────

    public async Task<PatientProfileDto> GetProfileAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientId);

        var user = await _uow.Users.GetByIdAsync(patient.UserId, cancellationToken)
            ?? throw new NotFoundException("User", patient.UserId);

        return ToProfileDto(patient, user, _protection);
    }

    public async Task<PatientProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Patient", userId);

        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        return ToProfileDto(patient, user, _protection);
    }

    public async Task<PatientProfileDto> UpdateProfileAsync(
        Guid userId, UpdatePatientProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Patient", userId);

        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (request.Address != null)               user.Address                   = request.Address;
        if (request.City != null)                  user.City                      = request.City;
        if (request.BloodType != null)             patient.BloodType              = request.BloodType;
        if (request.Allergies != null)             patient.Allergies              = request.Allergies;
        if (request.ChronicConditions != null)     patient.ChronicConditions      = request.ChronicConditions;
        if (request.EmergencyContactName != null)  patient.EmergencyContactName   = request.EmergencyContactName;
        if (request.EmergencyContactPhone != null) patient.EmergencyContactPhone  = request.EmergencyContactPhone;
        if (request.InsuranceProvider != null)     patient.InsuranceProvider      = request.InsuranceProvider;
        if (request.InsuranceNumber != null)       patient.InsuranceNumber        = _protection.Encrypt(request.InsuranceNumber);
        if (request.PreferredLanguage.HasValue)    patient.PreferredLanguage      = request.PreferredLanguage.Value;

        _uow.Patients.Update(patient);
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Patient profile updated for user {UserId}", userId);
        return ToProfileDto(patient, user, _protection);
    }

    public async Task<PatientProfileDto> UpdateProfileByIdAsync(
        Guid patientId, Guid requestingUserId, UpdatePatientProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientId);

        var requestingUser = await _uow.Users.GetByIdAsync(requestingUserId, cancellationToken)
            ?? throw new NotFoundException("User", requestingUserId);

        if (patient.UserId != requestingUserId && requestingUser.Role != UserRole.Admin)
            throw new ForbiddenException("Vous ne pouvez modifier que votre propre profil.");

        return await UpdateProfileAsync(patient.UserId, request, cancellationToken);
    }

    // ── Medical history ───────────────────────────────────────────────────────

    public async Task<UpdateMedicalHistoryRequest> GetMedicalHistoryAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Patient", userId);

        return DecryptMedicalHistory(patient.MedicalHistory);
    }

    public async Task<UpdateMedicalHistoryRequest> UpdateMedicalHistoryAsync(
        Guid userId, UpdateMedicalHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Patient", userId);

        var json = JsonSerializer.Serialize(request, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        patient.MedicalHistory = _protection.Encrypt(json);

        _uow.Patients.Update(patient);
        await _uow.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Medical history updated for user {UserId}", userId);
        return request;
    }

    // ── Documents ─────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<PatientDocumentDto>> GetDocumentsAsync(
        Guid patientId, Guid requestingUserId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientId);

        var requestingUser = await _uow.Users.GetByIdAsync(requestingUserId, cancellationToken)
            ?? throw new NotFoundException("User", requestingUserId);

        if (patient.UserId != requestingUserId
            && requestingUser.Role != UserRole.Doctor
            && requestingUser.Role != UserRole.Admin)
            throw new ForbiddenException("Accès refusé.");

        var docs = await _uow.PatientDocuments.FindAsync(d => d.PatientId == patient.UserId, cancellationToken);
        return docs.Select(ToDocumentDto).ToList();
    }

    public async Task<PatientDocumentDto> UploadDocumentAsync(
        Guid patientId, Guid requestingUserId,
        FileUploadRequest upload, DocumentType documentType, string? description,
        CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientId);

        var requestingUser = await _uow.Users.GetByIdAsync(requestingUserId, cancellationToken)
            ?? throw new NotFoundException("User", requestingUserId);

        if (patient.UserId != requestingUserId
            && requestingUser.Role != UserRole.Doctor
            && requestingUser.Role != UserRole.Admin)
            throw new ForbiddenException("Accès refusé.");

        if (upload.Length > 10 * 1024 * 1024)
            throw new BusinessRuleException("Le fichier dépasse la limite de 10 Mo.");

        if (!AllowedDocumentMimes.Contains(upload.ContentType, StringComparer.OrdinalIgnoreCase))
            throw new BusinessRuleException("Type de fichier non autorisé. Formats acceptés : PDF, JPEG, PNG.");

        // Look up doctor entity ID if requester is a doctor
        Guid? doctorId = null;
        if (requestingUser.Role == UserRole.Doctor)
        {
            var doctor = await _uow.Doctors.FirstOrDefaultAsync(d => d.UserId == requestingUserId, cancellationToken);
            doctorId = doctor?.Id;
        }

        var folder  = $"patients/{patient.UserId}/documents";
        var fileUrl = await _storage.SaveAsync(upload.Content, upload.FileName, upload.ContentType, folder, cancellationToken);

        var doc = new PatientDocument
        {
            PatientId    = patient.UserId,
            DoctorId     = doctorId,
            DocumentType = documentType,
            FileName     = upload.FileName,
            FileUrl      = fileUrl,
            Description  = description?.Trim(),
        };

        await _uow.PatientDocuments.AddAsync(doc, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Document uploaded for patient {PatientId}", patientId);
        return ToDocumentDto(doc);
    }

    public async Task DeleteDocumentAsync(
        Guid patientId, Guid documentId, Guid requestingUserId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _uow.Patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientId);

        var doc = await _uow.PatientDocuments.GetByIdAsync(documentId, cancellationToken)
            ?? throw new NotFoundException("Document", documentId);

        if (doc.PatientId != patient.UserId)
            throw new ForbiddenException("Ce document n'appartient pas à ce patient.");

        var requestingUser = await _uow.Users.GetByIdAsync(requestingUserId, cancellationToken)
            ?? throw new NotFoundException("User", requestingUserId);

        if (patient.UserId != requestingUserId
            && requestingUser.Role != UserRole.Doctor
            && requestingUser.Role != UserRole.Admin)
            throw new ForbiddenException("Accès refusé.");

        var fileUrl = doc.FileUrl;
        _uow.PatientDocuments.Remove(doc);
        await _uow.SaveChangesAsync(cancellationToken);

        await _storage.DeleteAsync(fileUrl, cancellationToken);
    }

    // ── Admin search ──────────────────────────────────────────────────────────

    public async Task<PagedResultDto<PatientSearchResultDto>> SearchAsync(
        string? search, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        page     = Math.Max(1, page);

        var (items, total) = await _uow.Patients.SearchAsync(search, page, pageSize, cancellationToken);

        var dtos = items.Select(p => new PatientSearchResultDto
        {
            Id           = p.Id,
            UserId       = p.UserId,
            FullName     = p.User.FullName,
            Email        = p.User.Email,
            PhoneNumber  = p.User.PhoneNumber,
            DateOfBirth  = p.User.DateOfBirth,
            City         = p.User.City,
            RegisteredAt = p.CreatedAt,
        }).ToList();

        return PagedResultDto<PatientSearchResultDto>.Create(dtos, total, page, pageSize);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static PatientProfileDto ToProfileDto(
        Domain.Entities.Patient patient, Domain.Entities.User user,
        IDataProtectionService protection) => new()
    {
        Id                    = patient.Id,
        UserId                = patient.UserId,
        FullName              = user.FullName,
        Email                 = user.Email,
        PhoneNumber           = user.PhoneNumber,
        Gender                = user.Gender,
        DateOfBirth           = user.DateOfBirth,
        Address               = user.Address,
        City                  = user.City,
        BloodType             = patient.BloodType,
        Allergies             = patient.Allergies,
        ChronicConditions     = patient.ChronicConditions,
        EmergencyContactName  = patient.EmergencyContactName,
        EmergencyContactPhone = patient.EmergencyContactPhone,
        InsuranceProvider     = patient.InsuranceProvider,
        InsuranceNumber       = patient.InsuranceNumber is null
                                    ? null
                                    : protection.TryDecrypt(patient.InsuranceNumber) ?? patient.InsuranceNumber,
        PreferredLanguage     = patient.PreferredLanguage,
        ProfilePictureUrl     = user.ProfilePictureUrl,
    };

    private static PatientDocumentDto ToDocumentDto(PatientDocument d) => new()
    {
        Id           = d.Id,
        DocumentType = d.DocumentType,
        FileName     = d.FileName,
        FileUrl      = d.FileUrl,
        Description  = d.Description,
        CreatedAt    = d.CreatedAt,
    };

    private UpdateMedicalHistoryRequest DecryptMedicalHistory(string? encrypted)
    {
        if (string.IsNullOrEmpty(encrypted))
            return new UpdateMedicalHistoryRequest();

        var json = _protection.TryDecrypt(encrypted);
        if (json is null) return new UpdateMedicalHistoryRequest();

        return JsonSerializer.Deserialize<UpdateMedicalHistoryRequest>(json,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            ?? new UpdateMedicalHistoryRequest();
    }
}
