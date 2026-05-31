using Xunit;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Doctors;
using DoctorConnect.Application.Services;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Application.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoctorConnect.UnitTests.Services;

/// <summary>
/// Unit tests for <see cref="DoctorService"/>.
/// All dependencies are mocked — no database or network calls.
/// </summary>
public class DoctorServiceTests
{
    // ── Fixture ───────────────────────────────────────────────────────────────

    private readonly Mock<IUnitOfWork>        _uowMock   = new(MockBehavior.Strict);
    private readonly Mock<ICacheService>      _cacheMock = new();
    private readonly Mock<IDoctorRepository>  _doctors   = new(MockBehavior.Strict);
    private readonly Mock<ISpecialtyRepository> _specialties = new(MockBehavior.Strict);

    private DoctorService CreateSut()
    {
        _uowMock.Setup(u => u.Doctors).Returns(_doctors.Object);
        _uowMock.Setup(u => u.Specialties).Returns(_specialties.Object);
        return new DoctorService(_uowMock.Object, _cacheMock.Object, NullLogger<DoctorService>.Instance);
    }

    private static readonly Guid _doctorId     = Guid.NewGuid();
    private static readonly Guid _doctorUserId = Guid.NewGuid();

    private static readonly Specialty _specialty = new()
    {
        Id     = Guid.NewGuid(),
        Code   = "GENERAL",
        NameFr = "Médecin Généraliste",
        NameAr = "طبيب عام",
    };

    private static Doctor BuildDoctor(bool withUser = true) => new()
    {
        Id          = _doctorId,
        UserId      = _doctorUserId,
        SpecialtyId = _specialty.Id,
        Specialty   = _specialty,
        ClinicName                  = "Clinique Test",
        City                        = "Tunis",
        ConsultationDurationMinutes = 30,
        IsAvailable                 = true,
        Availabilities              = [],
        User = withUser
            ? new User { Id = _doctorUserId, FirstName = "Mehdi", LastName = "Trabelsi", Email = "mehdi@test.tn" }
            : null!,
    };

    // ── SearchAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task SearchAsync_WithNoDateFilter_CachesAndReturnsPagedResult()
    {
        var sut   = CreateSut();
        var query = new SearchDoctorsQuery { Page = 1, PageSize = 10 };

        // Cache miss on first call
        _cacheMock
            .Setup(c => c.GetAsync<PagedResultDto<DoctorSummaryDto>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PagedResultDto<DoctorSummaryDto>?)null);

        _doctors
            .Setup(d => d.SearchAsync(
                null, null, null, null, null, null, null,
                DoctorSortBy.Rating, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Doctor> { BuildDoctor() }.AsReadOnly(), 1));

        _cacheMock
            .Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<PagedResultDto<DoctorSummaryDto>>(),
                It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await sut.SearchAsync(query, CancellationToken.None);

        result.Should().NotBeNull();
        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);

        // Verify the result was cached
        _cacheMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<PagedResultDto<DoctorSummaryDto>>(),
                TimeSpan.FromMinutes(5), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SearchAsync_WithDateFilter_SkipsCacheAndReturnsLiveData()
    {
        var sut   = CreateSut();
        var query = new SearchDoctorsQuery
        {
            Page     = 1,
            PageSize = 10,
            Date     = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
        };

        _doctors
            .Setup(d => d.SearchAsync(
                null, null, null, query.Date, null, null, null,
                DoctorSortBy.Rating, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Doctor>().AsReadOnly(), 0));

        var result = await sut.SearchAsync(query, CancellationToken.None);

        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();

        // When a date filter is present the result must NOT be cached
        _cacheMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SearchAsync_WhenCacheHit_ReturnsCachedResultWithoutHittingRepository()
    {
        var sut   = CreateSut();
        var query = new SearchDoctorsQuery { Page = 1, PageSize = 10 };

        var cached = PagedResultDto<DoctorSummaryDto>.Create([], 0, 1, 10);

        _cacheMock
            .Setup(c => c.GetAsync<PagedResultDto<DoctorSummaryDto>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cached);

        var result = await sut.SearchAsync(query, CancellationToken.None);

        result.Should().BeSameAs(cached);

        // Repository must NOT have been called
        _doctors.Verify(
            d => d.SearchAsync(It.IsAny<string?>(), It.IsAny<Guid?>(), It.IsAny<string?>(),
                It.IsAny<DateOnly?>(), It.IsAny<double?>(), It.IsAny<double?>(),
                It.IsAny<double?>(), It.IsAny<DoctorSortBy>(), It.IsAny<int>(),
                It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WhenDoctorNotFound_ThrowsNotFoundException()
    {
        var sut = CreateSut();

        // Cache miss
        _cacheMock
            .Setup(c => c.GetAsync<DoctorDetailDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DoctorDetailDto?)null);

        _doctors
            .Setup(d => d.GetWithUserAsync(_doctorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Doctor?)null);

        var act = () => sut.GetByIdAsync(_doctorId, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Doctor*");
    }

    // ── UpdateProfileAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateProfileAsync_WhenNotOwner_ThrowsForbiddenException()
    {
        var sut              = CreateSut();
        var requestingUserId = Guid.NewGuid(); // a different user
        var anotherDoctor    = new Doctor { Id = Guid.NewGuid(), UserId = requestingUserId }; // owns a different doctor profile

        _doctors
            .Setup(d => d.GetByUserIdAsync(requestingUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anotherDoctor);

        var request = new UpdateDoctorRequest { ClinicName = "New Clinic" };

        var act = () => sut.UpdateProfileAsync(_doctorId, requestingUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task UpdateProfileAsync_WhenInvalidSlotDuration_ThrowsBusinessRuleException()
    {
        var sut              = CreateSut();
        var doctor           = BuildDoctor();
        var requestingUserId = _doctorUserId;

        // Ownership check passes — same doctor
        _doctors
            .Setup(d => d.GetByUserIdAsync(requestingUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doctor);

        var request = new UpdateDoctorRequest { ConsultationDurationMinutes = 25 }; // invalid (not 15/30/45/60)

        var act = () => sut.UpdateProfileAsync(_doctorId, requestingUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*15, 30, 45, 60*");
    }
}
