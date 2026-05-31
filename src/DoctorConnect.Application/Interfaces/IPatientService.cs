using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Patients;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Application.Interfaces;

public interface IPatientService
{
    Task<PatientProfileDto> GetProfileAsync(Guid patientId, CancellationToken cancellationToken = default);

    Task<PatientProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<PatientProfileDto> UpdateProfileAsync(Guid userId, UpdatePatientProfileRequest request, CancellationToken cancellationToken = default);

    Task<PatientProfileDto> UpdateProfileByIdAsync(Guid patientId, Guid requestingUserId, UpdatePatientProfileRequest request, CancellationToken cancellationToken = default);

    Task<UpdateMedicalHistoryRequest> GetMedicalHistoryAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<UpdateMedicalHistoryRequest> UpdateMedicalHistoryAsync(Guid userId, UpdateMedicalHistoryRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientDocumentDto>> GetDocumentsAsync(Guid patientId, Guid requestingUserId, CancellationToken cancellationToken = default);

    Task<PatientDocumentDto> UploadDocumentAsync(Guid patientId, Guid requestingUserId, FileUploadRequest upload, DocumentType documentType, string? description, CancellationToken cancellationToken = default);

    Task DeleteDocumentAsync(Guid patientId, Guid documentId, Guid requestingUserId, CancellationToken cancellationToken = default);

    Task<PagedResultDto<PatientSearchResultDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);
}
