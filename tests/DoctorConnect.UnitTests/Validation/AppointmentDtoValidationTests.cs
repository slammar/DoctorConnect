using System.ComponentModel.DataAnnotations;
using Xunit;
using DoctorConnect.Application.DTOs.Appointments;
using FluentAssertions;

namespace DoctorConnect.UnitTests.Validation;

/// <summary>
/// Tests DataAnnotations constraints on appointment request DTOs.
/// Uses <see cref="Validator.TryValidateObject"/> — no service layer involved.
/// </summary>
public class AppointmentDtoValidationTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static IList<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        var ctx     = new ValidationContext(model);
        Validator.TryValidateObject(model, ctx, results, validateAllProperties: true);
        return results;
    }

    private static bool IsValid(object model) => Validate(model).Count == 0;

    // ── CreateAppointmentRequest ──────────────────────────────────────────────

    [Fact]
    public void CreateAppointmentRequest_WithValidData_PassesValidation()
    {
        var req = new CreateAppointmentRequest
        {
            DoctorId    = Guid.NewGuid(),
            ScheduledAt = DateTime.UtcNow.AddHours(2),
            Reason      = "Consultation de suivi",
        };

        IsValid(req).Should().BeTrue();
    }

    [Fact]
    public void CreateAppointmentRequest_WithGuidEmpty_PassesRequiredCheck()
    {
        // DataAnnotations [Required] on a non-nullable Guid does not reject Guid.Empty
        // because the value is not null. Business-rule validation happens in the service layer.
        var req = new CreateAppointmentRequest
        {
            DoctorId    = Guid.Empty,
            ScheduledAt = DateTime.UtcNow.AddHours(2),
        };

        // No DataAnnotations violation — empty Guid is a valid non-null value
        IsValid(req).Should().BeTrue();
    }

    [Fact]
    public void CreateAppointmentRequest_WhenReasonExceedsMaxLength_FailsValidation()
    {
        var req = new CreateAppointmentRequest
        {
            DoctorId    = Guid.NewGuid(),
            ScheduledAt = DateTime.UtcNow.AddHours(2),
            Reason      = new string('x', 501), // 501 chars > MaxLength(500)
        };

        var errors = Validate(req);
        errors.Should().ContainSingle(e => e.MemberNames.Contains(nameof(CreateAppointmentRequest.Reason)));
    }

    // ── CancelAppointmentRequest ──────────────────────────────────────────────

    [Fact]
    public void CancelAppointmentRequest_WithValidReason_PassesValidation()
    {
        var req = new CancelAppointmentRequest { Reason = "Indisponibilité imprévue." };
        IsValid(req).Should().BeTrue();
    }

    [Fact]
    public void CancelAppointmentRequest_WithEmptyReason_FailsValidation()
    {
        var req = new CancelAppointmentRequest { Reason = "" };

        var errors = Validate(req);
        errors.Should().NotBeEmpty();
    }

    [Fact]
    public void CancelAppointmentRequest_WithTooShortReason_FailsValidation()
    {
        var req = new CancelAppointmentRequest { Reason = "Short" }; // < 10 chars

        var errors = Validate(req);
        errors.Should().ContainSingle(e => e.MemberNames.Contains(nameof(CancelAppointmentRequest.Reason)));
    }

    [Fact]
    public void CancelAppointmentRequest_WhenReasonExceedsMaxLength_FailsValidation()
    {
        var req = new CancelAppointmentRequest { Reason = new string('x', 501) };

        var errors = Validate(req);
        errors.Should().ContainSingle(e => e.MemberNames.Contains(nameof(CancelAppointmentRequest.Reason)));
    }

    // ── RescheduleAppointmentRequest ──────────────────────────────────────────

    [Fact]
    public void RescheduleAppointmentRequest_WithFutureDate_PassesValidation()
    {
        var req = new RescheduleAppointmentRequest
        {
            NewScheduledAt = DateTime.UtcNow.AddHours(3),
        };

        IsValid(req).Should().BeTrue();
    }

    [Fact]
    public void RescheduleAppointmentRequest_WhenReasonExceedsMaxLength_FailsValidation()
    {
        var req = new RescheduleAppointmentRequest
        {
            NewScheduledAt = DateTime.UtcNow.AddHours(3),
            Reason         = new string('x', 501),
        };

        var errors = Validate(req);
        errors.Should().ContainSingle(e => e.MemberNames.Contains(nameof(RescheduleAppointmentRequest.Reason)));
    }

    // ── UpdateAppointmentRequest ──────────────────────────────────────────────

    [Fact]
    public void UpdateAppointmentRequest_WithAllNulls_PassesValidation()
    {
        // UpdateAppointmentRequest is a full PATCH — every field is optional
        var req = new UpdateAppointmentRequest();
        IsValid(req).Should().BeTrue();
    }

    [Fact]
    public void UpdateAppointmentRequest_WhenNotesExceedsMaxLength_FailsValidation()
    {
        var req = new UpdateAppointmentRequest { Notes = new string('x', 2001) };

        var errors = Validate(req);
        errors.Should().ContainSingle(e => e.MemberNames.Contains(nameof(UpdateAppointmentRequest.Notes)));
    }
}
