using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DoctorConnect.API.Swagger.Examples;

/// <summary>
/// Injects Auth request/response examples (login, register, refresh).
/// </summary>
public sealed class AuthExamplesFilter : IOperationFilter
{
    private static readonly OpenApiObject LoginRequestExample = new()
    {
        ["email"]    = new OpenApiString("patient@doctorconnect.tn"),
        ["password"] = new OpenApiString("P@ssw0rd!Secure")
    };

    private static readonly OpenApiObject LoginResponseExample = new()
    {
        ["accessToken"]  = new OpenApiString("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."),
        ["refreshToken"] = new OpenApiString("dGhpcyBpcyBhIHJlZnJlc2ggdG9rZW4..."),
        ["expiresAt"]    = new OpenApiString("2026-04-09T11:00:00Z"),
        ["user"]         = new OpenApiObject
        {
            ["id"]               = new OpenApiString("a1b2c3d4-0000-0000-0000-000000000001"),
            ["fullName"]         = new OpenApiString("Amine Ben Salah"),
            ["email"]            = new OpenApiString("patient@doctorconnect.tn"),
            ["role"]             = new OpenApiString("Patient"),
            ["profilePictureUrl"]= new OpenApiNull()
        }
    };

    private static readonly OpenApiObject RegisterRequestExample = new()
    {
        ["firstName"]      = new OpenApiString("Amine"),
        ["lastName"]       = new OpenApiString("Ben Salah"),
        ["email"]          = new OpenApiString("patient@doctorconnect.tn"),
        ["password"]       = new OpenApiString("P@ssw0rd!Secure"),
        ["confirmPassword"]= new OpenApiString("P@ssw0rd!Secure"),
        ["phoneNumber"]    = new OpenApiString("+216 22 123 456"),
        ["gender"]         = new OpenApiInteger(0),
        ["role"]           = new OpenApiInteger(0)
    };

    private static readonly OpenApiObject ForgotPasswordRequestExample = new()
    {
        ["phoneNumber"] = new OpenApiString("+21692123456")
    };

    private static readonly OpenApiObject ResetPasswordRequestExample = new()
    {
        ["phoneNumber"]     = new OpenApiString("+21692123456"),
        ["otp"]             = new OpenApiString("482910"),
        ["newPassword"]     = new OpenApiString("NewP@ssw0rd!"),
        ["confirmPassword"] = new OpenApiString("NewP@ssw0rd!")
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var controllerName = context.MethodInfo.DeclaringType?.Name;
        if (controllerName != "AuthController")
            return;

        var actionName = context.MethodInfo.Name;

        switch (actionName)
        {
            case "Login":
                InjectRequestExample(operation, LoginRequestExample);
                InjectResponseExample(operation, "200", LoginResponseExample);
                break;
            case "Register":
                InjectRequestExample(operation, RegisterRequestExample);
                InjectResponseExample(operation, "201", LoginResponseExample);
                break;
            case "ForgotPassword":
                InjectRequestExample(operation, ForgotPasswordRequestExample);
                break;
            case "ResetPassword":
                InjectRequestExample(operation, ResetPasswordRequestExample);
                break;
        }
    }

    private static void InjectRequestExample(OpenApiOperation op, OpenApiObject example)
    {
        if (op.RequestBody is null) return;
        foreach (var content in op.RequestBody.Content.Values)
            content.Example = example;
    }

    private static void InjectResponseExample(OpenApiOperation op, string code, OpenApiObject example)
    {
        if (!op.Responses.TryGetValue(code, out var response)) return;
        foreach (var content in response.Content.Values)
            content.Example = example;
    }
}
