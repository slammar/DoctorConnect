using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Reviews;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Application.Services;

public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<ReviewService> _logger;

    public ReviewService(IUnitOfWork uow, ILogger<ReviewService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<ReviewDto> CreateAsync(
        Guid patientUserId, CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _uow.Appointments.GetWithDetailsAsync(request.AppointmentId, cancellationToken)
            ?? throw new NotFoundException("Appointment", request.AppointmentId);

        if (appointment.PatientId != patientUserId)
            throw new UnauthorizedException("Vous ne pouvez évaluer que vos propres rendez-vous.");

        if (appointment.Status != AppointmentStatus.Completed)
            throw new BusinessRuleException("Vous ne pouvez évaluer qu'un rendez-vous terminé.");

        if (await _uow.Reviews.HasReviewForAppointmentAsync(request.AppointmentId, cancellationToken))
            throw new ConflictException("Vous avez déjà évalué ce rendez-vous.");

        var review = new Review
        {
            DoctorId      = appointment.DoctorId,
            PatientId     = patientUserId,
            AppointmentId = request.AppointmentId,
            Rating        = request.Rating,
            Comment       = request.Comment?.Trim(),
            IsVerified    = false,
        };

        await _uow.Reviews.AddAsync(review, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Review {ReviewId} created for doctor {DoctorId}", review.Id, review.DoctorId);

        return await BuildDtoAsync(review, patientUserId, cancellationToken);
    }

    public async Task<PagedResultDto<ReviewDto>> GetByDoctorIdAsync(
        Guid doctorId, GetDoctorReviewsQuery query,
        CancellationToken cancellationToken = default)
    {
        var page     = query.GetValidatedPage();
        var pageSize = query.GetValidatedPageSize();

        var items = await _uow.Reviews.GetByDoctorIdAsync(doctorId, page, pageSize, cancellationToken);
        var total = await _uow.Reviews.CountByDoctorIdAsync(doctorId, cancellationToken);

        var dtos = items.Select(MapToDto).ToList();
        return PagedResultDto<ReviewDto>.Create(dtos, total, page, pageSize);
    }

    public async Task<ReviewDto> UpdateAsync(
        Guid reviewId, Guid patientUserId, UpdateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var review = await _uow.Reviews.GetByIdAsync(reviewId, cancellationToken)
            ?? throw new NotFoundException("Review", reviewId);

        if (review.PatientId != patientUserId)
            throw new UnauthorizedException("Vous ne pouvez modifier que vos propres avis.");

        if (request.Rating.HasValue) review.Rating  = request.Rating.Value;
        if (request.Comment != null) review.Comment = request.Comment.Trim();

        // Every edit goes back to the moderation queue
        review.IsVerified = false;

        _uow.Reviews.Update(review);
        await _uow.SaveChangesAsync(cancellationToken);

        await UpdateDoctorRatingAsync(review.DoctorId, cancellationToken);

        return await BuildDtoAsync(review, patientUserId, cancellationToken);
    }

    public async Task DeleteAsync(Guid reviewId, Guid userId, CancellationToken cancellationToken = default)
    {
        var review = await _uow.Reviews.GetByIdAsync(reviewId, cancellationToken)
            ?? throw new NotFoundException("Review", reviewId);

        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (review.PatientId != userId && user.Role != UserRole.Admin)
            throw new UnauthorizedException("Vous ne pouvez pas supprimer cet avis.");

        var doctorId = review.DoctorId;
        _uow.Reviews.Remove(review);
        await _uow.SaveChangesAsync(cancellationToken);

        await UpdateDoctorRatingAsync(doctorId, cancellationToken);
    }

    public async Task<PagedResultDto<ReviewDto>> GetPendingAsync(
        GetPendingReviewsQuery query,
        CancellationToken cancellationToken = default)
    {
        var page     = query.GetValidatedPage();
        var pageSize = query.GetValidatedPageSize();

        var (items, total) = await _uow.Reviews.GetPendingAsync(page, pageSize, query.ReportedOnly, cancellationToken);

        var dtos = items.Select(MapToDto).ToList();
        return PagedResultDto<ReviewDto>.Create(dtos, total, page, pageSize);
    }

    public async Task<ReviewDto> ModerateAsync(
        Guid reviewId, Guid adminUserId, ModerateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var review = await _uow.Reviews.GetByIdAsync(reviewId, cancellationToken)
            ?? throw new NotFoundException("Review", reviewId);

        if (request.Approve)
        {
            review.IsVerified     = true;
            review.ModerationNote = request.Note?.Trim();
            _uow.Reviews.Update(review);
            await _uow.SaveChangesAsync(cancellationToken);

            await UpdateDoctorRatingAsync(review.DoctorId, cancellationToken);

            _logger.LogInformation("Admin {AdminId} approved review {ReviewId}", adminUserId, reviewId);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Note))
                throw new BusinessRuleException("Une note est requise pour le rejet.");

            review.ModerationNote = request.Note.Trim();
            var doctorId = review.DoctorId;

            _uow.Reviews.Remove(review); // soft-delete
            await _uow.SaveChangesAsync(cancellationToken);

            await UpdateDoctorRatingAsync(doctorId, cancellationToken);

            _logger.LogInformation("Admin {AdminId} rejected review {ReviewId}. Note: {Note}", adminUserId, reviewId, request.Note);
        }

        return await BuildDtoAsync(review, review.PatientId, cancellationToken);
    }

    public async Task<PagedResultDto<ReviewDto>> GetPendingForDoctorAsync(
        Guid doctorUserId, GetPendingReviewsQuery query,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _uow.Doctors.GetByUserIdAsync(doctorUserId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorUserId);

        var page     = query.GetValidatedPage();
        var pageSize = query.GetValidatedPageSize();

        var pending = await _uow.Reviews.GetPendingByDoctorIdAsync(doctor.Id, page, pageSize, cancellationToken);
        var (items, total) = pending;

        return PagedResultDto<ReviewDto>.Create(items.Select(MapToDto).ToList(), total, page, pageSize);
    }

    public async Task DoctorModerateAsync(
        Guid reviewId, Guid doctorUserId, bool approve,
        CancellationToken cancellationToken = default)
    {
        var review = await _uow.Reviews.GetByIdAsync(reviewId, cancellationToken)
            ?? throw new NotFoundException("Review", reviewId);

        var doctor = await _uow.Doctors.GetByUserIdAsync(doctorUserId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorUserId);

        if (review.DoctorId != doctor.Id)
            throw new UnauthorizedException("Cet avis ne concerne pas votre profil.");

        if (approve)
        {
            review.IsVerified = true;
            _uow.Reviews.Update(review);
            await _uow.SaveChangesAsync(cancellationToken);
            await UpdateDoctorRatingAsync(review.DoctorId, cancellationToken);
            _logger.LogInformation("Doctor {DoctorId} approved review {ReviewId}", doctor.Id, reviewId);
        }
        else
        {
            var doctorId = review.DoctorId;
            _uow.Reviews.Remove(review);
            await _uow.SaveChangesAsync(cancellationToken);
            await UpdateDoctorRatingAsync(doctorId, cancellationToken);
            _logger.LogInformation("Doctor {DoctorId} removed review {ReviewId}", doctor.Id, reviewId);
        }
    }

    private async Task UpdateDoctorRatingAsync(Guid doctorId, CancellationToken cancellationToken)
    {
        var avgRating    = await _uow.Reviews.GetAverageRatingAsync(doctorId, cancellationToken);
        var totalCount   = await _uow.Reviews.CountByDoctorIdAsync(doctorId, cancellationToken);

        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken);
        if (doctor is null) return;

        doctor.Rating       = (decimal)avgRating;
        doctor.TotalReviews = totalCount;
        _uow.Doctors.Update(doctor);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    private static ReviewDto MapToDto(Review r) => new()
    {
        Id            = r.Id,
        DoctorId      = r.DoctorId,
        PatientId     = r.PatientId,
        AppointmentId = r.AppointmentId,
        Rating        = r.Rating,
        Comment       = r.Comment,
        IsVerified    = r.IsVerified,
        IsReported    = r.IsReported,
        PatientName   = r.Patient?.FullName ?? "Patient",
        CreatedAt     = r.CreatedAt,
    };

    private async Task<ReviewDto> BuildDtoAsync(Review review, Guid patientUserId, CancellationToken cancellationToken)
    {
        var patient = await _uow.Users.GetByIdAsync(patientUserId, cancellationToken);
        return new ReviewDto
        {
            Id            = review.Id,
            DoctorId      = review.DoctorId,
            PatientId     = review.PatientId,
            AppointmentId = review.AppointmentId,
            Rating        = review.Rating,
            Comment       = review.Comment,
            IsVerified    = review.IsVerified,
            IsReported    = review.IsReported,
            PatientName   = patient?.FullName ?? "Patient",
            CreatedAt     = review.CreatedAt,
        };
    }
}
