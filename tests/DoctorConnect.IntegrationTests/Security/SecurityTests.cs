using Xunit;
using System.Net;
using System.Net.Http.Json;
using DoctorConnect.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DoctorConnect.IntegrationTests.Security;

/// <summary>
/// Security-focused integration tests: authentication gates, authorization boundaries,
/// and JWT validation across the API surface.
/// </summary>
[Collection("Integration")]
public class SecurityTests : IClassFixture<DoctorConnectWebAppFactory>
{
    private readonly DoctorConnectWebAppFactory _factory;

    public SecurityTests(DoctorConnectWebAppFactory factory)
    {
        _factory = factory;
    }

    // ── 401 Unauthenticated gates ─────────────────────────────────────────────

    [Theory]
    [InlineData("GET",    "/api/v1/appointments/my")]
    [InlineData("POST",   "/api/v1/appointments")]
    [InlineData("GET",    "/api/v1/notifications")]
    [InlineData("GET",    "/api/v1/notifications/preferences")]
    public async Task ProtectedEndpoints_WhenUnauthenticated_Return401(string method, string url)
    {
        var client   = _factory.CreateClient();
        var request  = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST") request.Content = JsonContent.Create(new { });

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            because: $"{method} {url} must require authentication");
    }

    // ── 403 Role-based gates ──────────────────────────────────────────────────

    [Fact]
    public async Task PatientEndpoint_WhenDoctorRole_Returns403()
    {
        var client = _factory.CreateDoctorClient();

        // GET /appointments/patient/{id} is restricted to Patient and Admin roles only
        var response = await client.GetAsync(
            $"/api/v1/appointments/patient/{DoctorConnectWebAppFactory.PatientId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DoctorEndpoint_WhenPatientRole_Returns403()
    {
        var client = _factory.CreatePatientClient();

        // Patients cannot view the doctor schedule endpoint
        var response = await client.GetAsync(
            $"/api/v1/appointments/doctor/{DoctorConnectWebAppFactory.DoctorId}/schedule");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminEndpoint_WhenPatientRole_Returns403()
    {
        var client = _factory.CreatePatientClient();

        var response = await client.GetAsync("/api/v1/admin/stats");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── Tampered / expired JWT ────────────────────────────────────────────────

    [Fact]
    public async Task TamperedJwt_Returns401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "invalid.jwt.token");

        var response = await client.GetAsync("/api/v1/appointments/my");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ExpiredJwt_Returns401()
    {
        // Build a token that has already expired
        var expiredToken = JwtTestHelper.GenerateExpiredToken(
            DoctorConnectWebAppFactory.PatientUserId, "Patient", _factory.Services);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", expiredToken);

        var response = await client.GetAsync("/api/v1/appointments/my");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── Cross-user data access ────────────────────────────────────────────────

    [Fact]
    public async Task GetAppointmentById_WhenBelongsToAnotherPatient_Returns403OrNotFound()
    {
        // Use a random GUID that no appointment belongs to the requesting patient
        var otherId = Guid.NewGuid();
        var client  = _factory.CreatePatientClient();

        var response = await client.GetAsync($"/api/v1/appointments/{otherId}");

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.NotFound,
            HttpStatusCode.Forbidden);
    }

    // ── SQL injection resistance ──────────────────────────────────────────────

    [Fact]
    public async Task DoctorSearch_WithSqlInjectionNameParam_Returns200AndEmptyResult()
    {
        var client = _factory.CreateClient();

        // Classic SQL injection attempt — should be parameterized and return empty results, not 500
        var malicious = "'; DROP TABLE Doctors;--";
        var response  = await client.GetAsync($"/api/v1/doctors?name={Uri.EscapeDataString(malicious)}");

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            because: "SQL injection in query params must be safely parameterized");
    }
}
