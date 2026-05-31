using Xunit;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DoctorConnect.Application.DTOs.Appointments;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DoctorConnect.IntegrationTests.Controllers;

/// <summary>
/// End-to-end integration tests for <c>/api/v1/appointments</c>.
/// These tests hit a real (or InMemory) database and the full ASP.NET Core pipeline.
/// </summary>
[Collection("Integration")]
public class AppointmentsControllerTests : IClassFixture<DoctorConnectWebAppFactory>
{
    private readonly DoctorConnectWebAppFactory _factory;
    private const string BaseUrl = "/api/v1/appointments";

    public AppointmentsControllerTests(DoctorConnectWebAppFactory factory)
    {
        _factory = factory;
    }

    // ── Authentication gate ───────────────────────────────────────────────────

    [Fact]
    public async Task GetMyAppointments_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"{BaseUrl}/my");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── GET /my (paginated patient list) ─────────────────────────────────────

    [Fact]
    public async Task GetMyAppointments_WhenAuthenticatedPatient_Returns200WithPagedResult()
    {
        var client = _factory.CreatePatientClient();

        var response = await client.GetAsync($"{BaseUrl}/my?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Pagination headers must be present
        response.Headers.Contains("X-Total-Count").Should().BeTrue();
        response.Headers.Contains("X-Total-Pages").Should().BeTrue();

        var body = await response.Content
            .ReadFromJsonAsync<ApiResponse<PagedResultDto<AppointmentSummaryDto>>>();
        body.Should().NotBeNull();
        body!.Success.Should().BeTrue();
        body.Data.Should().NotBeNull();
        body.Data!.Items.Should().NotBeNull();
    }

    [Fact]
    public async Task GetMyAppointments_WhenDoctorRole_Returns200WithDoctorAppointments()
    {
        // /my dispatches to GetDoctorAppointmentsAsync for Doctor role (returns their appointments)
        var client = _factory.CreateDoctorClient();

        var response = await client.GetAsync($"{BaseUrl}/my?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("X-Total-Count").Should().BeTrue();
    }

    // ── POST / (create appointment) ───────────────────────────────────────────

    [Fact]
    public async Task CreateAppointment_WhenValidRequest_Returns201WithAppointmentDetail()
    {
        var client = _factory.CreatePatientClient();

        // Schedule next Monday at 10:00 UTC (within doctor's available hours)
        var nextMonday = GetNextWeekday(DayOfWeek.Monday).AddHours(10);

        var request = new CreateAppointmentRequest
        {
            DoctorId    = DoctorConnectWebAppFactory.DoctorId,
            ScheduledAt = nextMonday,
            Reason      = "Consultation de suivi",
            IsFirstVisit = false,
            IsVirtual   = false,
        };

        var response = await client.PostAsJsonAsync(BaseUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        // API serializes enums as strings (JsonStringEnumConverter) — match that here.
        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() },
        };
        var body = await response.Content
            .ReadFromJsonAsync<ApiResponse<AppointmentDetailDto>>(jsonOptions);
        body!.Success.Should().BeTrue();
        body.Data.Should().NotBeNull();
        body.Data!.Doctor.Id.Should().Be(DoctorConnectWebAppFactory.DoctorId);
    }

    [Fact]
    public async Task CreateAppointment_WhenScheduledInPast_Returns422()
    {
        var client = _factory.CreatePatientClient();

        var request = new CreateAppointmentRequest
        {
            DoctorId    = DoctorConnectWebAppFactory.DoctorId,
            ScheduledAt = DateTime.UtcNow.AddMinutes(-10), // past
        };

        var response = await client.PostAsJsonAsync(BaseUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CreateAppointment_WhenDoctorDoesNotExist_Returns404()
    {
        var client = _factory.CreatePatientClient();

        var request = new CreateAppointmentRequest
        {
            DoctorId    = Guid.NewGuid(), // non-existent
            ScheduledAt = DateTime.UtcNow.AddDays(2),
        };

        var response = await client.PostAsJsonAsync(BaseUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── GET /{id} ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetById_WhenAppointmentDoesNotExist_Returns404()
    {
        var client = _factory.CreatePatientClient();

        var response = await client.GetAsync($"{BaseUrl}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── GET /doctor/{id}/schedule ─────────────────────────────────────────────

    [Fact]
    public async Task GetDoctorSchedule_WhenDoctorRole_Returns200()
    {
        var client = _factory.CreateDoctorClient();
        var today  = DateTime.UtcNow.ToString("yyyy-MM-dd");

        var response = await client.GetAsync(
            $"{BaseUrl}/doctor/{DoctorConnectWebAppFactory.DoctorId}/schedule?date={today}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadFromJsonAsync<ApiResponse<IReadOnlyList<AppointmentDetailDto>>>();
        body!.Success.Should().BeTrue();
        body.Data.Should().NotBeNull();
    }

    [Fact]
    public async Task GetDoctorSchedule_WhenPatientRole_Returns403()
    {
        var client = _factory.CreatePatientClient();

        var response = await client.GetAsync(
            $"{BaseUrl}/doctor/{DoctorConnectWebAppFactory.DoctorId}/schedule");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    private static DateTime GetNextWeekday(DayOfWeek day)
    {
        var date = DateTime.UtcNow.Date.AddDays(1);
        while (date.DayOfWeek != day) date = date.AddDays(1);
        return date;
    }
}
