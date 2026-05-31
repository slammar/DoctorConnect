using Xunit;
using System.Net;
using System.Net.Http.Json;
using DoctorConnect.Application.DTOs.Auth;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DoctorConnect.IntegrationTests.Controllers;

/// <summary>
/// End-to-end integration tests for <c>/api/v1/auth</c>.
/// Exercises the full ASP.NET Core + JWT pipeline against an InMemory database.
/// </summary>
[Collection("Integration")]
public class AuthControllerTests : IClassFixture<DoctorConnectWebAppFactory>
{
    private readonly DoctorConnectWebAppFactory _factory;
    private const string BaseUrl = "/api/v1/auth";

    public AuthControllerTests(DoctorConnectWebAppFactory factory)
    {
        _factory = factory;
    }

    // ── POST /register/patient ────────────────────────────────────────────────

    [Fact]
    public async Task RegisterPatient_WithValidPayload_Returns201AndTokens()
    {
        var client = _factory.CreateClient();

        var request = new RegisterPatientRequest
        {
            FirstName       = "Amine",
            LastName        = "Ben Salah",
            Email           = $"patient_{Guid.NewGuid():N}@test.tn",
            Password        = "Str0ng@Pass1",
            ConfirmPassword = "Str0ng@Pass1",
        };

        var response = await client.PostAsJsonAsync($"{BaseUrl}/register/patient", request);

        // POST /register/patient returns 201 Created (not 200 OK)
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        body.Should().NotBeNull();
        body!.Success.Should().BeTrue();
        body.Data.Should().NotBeNull();
        body.Data!.AccessToken.Should().NotBeNullOrWhiteSpace();
        body.Data.RefreshToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task RegisterPatient_WithMissingFirstName_Returns400()
    {
        var client = _factory.CreateClient();

        var request = new RegisterPatientRequest
        {
            FirstName       = "",               // required
            LastName        = "Ben Salah",
            Email           = "test@test.tn",
            Password        = "Str0ng@Pass1",
            ConfirmPassword = "Str0ng@Pass1",
        };

        var response = await client.PostAsJsonAsync($"{BaseUrl}/register/patient", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RegisterPatient_WhenPasswordMismatch_Returns400()
    {
        var client = _factory.CreateClient();

        var request = new RegisterPatientRequest
        {
            FirstName       = "Amine",
            LastName        = "Test",
            Email           = $"pm_{Guid.NewGuid():N}@test.tn",
            Password        = "Str0ng@Pass1",
            ConfirmPassword = "Different@Pass2",
        };

        var response = await client.PostAsJsonAsync($"{BaseUrl}/register/patient", request);

        response.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity);
    }

    // ── POST /login ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Login_WithInvalidCredentials_Returns401()
    {
        var client = _factory.CreateClient();

        var request = new LoginRequest
        {
            Email    = "nobody@nowhere.tn",
            Password = "WrongPassword1!",
        };

        var response = await client.PostAsJsonAsync($"{BaseUrl}/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithMissingBody_Returns400()
    {
        var client = _factory.CreateClient();

        // Send an empty object — required fields missing
        var response = await client.PostAsJsonAsync($"{BaseUrl}/login", new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── POST /refresh-token ───────────────────────────────────────────────────

    [Fact]
    public async Task RefreshToken_WithInvalidToken_Returns401()
    {
        var client = _factory.CreateClient();

        var request = new RefreshTokenRequest
        {
            RefreshToken = "this-is-not-a-valid-token",
        };

        var response = await client.PostAsJsonAsync($"{BaseUrl}/refresh-token", request);

        response.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.BadRequest);
    }

    // ── POST /forgot-password ─────────────────────────────────────────────────

    [Fact]
    public async Task ForgotPassword_WithUnknownPhone_Returns200ForSecurityObscurity()
    {
        // The endpoint always returns 200 — it never reveals whether the phone is registered.
        // This prevents phone-number enumeration attacks.
        var client = _factory.CreateClient();

        var request = new ForgotPasswordRequest { PhoneNumber = "+21699000000" };

        var response = await client.PostAsJsonAsync($"{BaseUrl}/forgot-password", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
