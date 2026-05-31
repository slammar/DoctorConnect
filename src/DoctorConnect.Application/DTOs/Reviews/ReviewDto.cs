using System.ComponentModel.DataAnnotations;

namespace DoctorConnect.Application.DTOs.Reviews;

public class CreateReviewRequest
{
    [Required]
    public Guid AppointmentId { get; set; }

    [Required, Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public int Rating { get; set; }

    [MaxLength(2000)]
    public string? Comment { get; set; }
}

public class UpdateReviewRequest
{
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public int? Rating { get; set; }

    [MaxLength(2000)]
    public string? Comment { get; set; }
}

public class ReviewDto
{
    public Guid Id { get; init; }
    public Guid DoctorId { get; init; }
    public Guid PatientId { get; init; }
    public Guid AppointmentId { get; init; }
    public int Rating { get; init; }
    public string? Comment { get; init; }
    public bool IsVerified { get; init; }
    public bool IsReported { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}

public class GetDoctorReviewsQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int GetValidatedPageSize() => Math.Clamp(PageSize, 1, 50);
    public int GetValidatedPage() => Math.Max(1, Page);
}

public class ModerateReviewRequest
{
    [Required]
    public bool Approve { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }
}

public class GetPendingReviewsQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public bool ReportedOnly { get; set; } = false;
    public int GetValidatedPageSize() => Math.Clamp(PageSize, 1, 50);
    public int GetValidatedPage() => Math.Max(1, Page);
}

public class DoctorModerateRequest
{
    [Required]
    public bool Approve { get; set; }
}
