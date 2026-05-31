using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DoctorConnect.API.Swagger;

/// <summary>
/// Adds JWT security requirements per-operation instead of globally.
/// - Endpoints with [Authorize] get the 🔒 padlock in Swagger UI.
/// - Endpoints with [AllowAnonymous] or no [Authorize] stay unlocked.
/// - Overrides the global AddSecurityRequirement which incorrectly applies to all endpoints.
/// </summary>
public sealed class AuthorizeCheckOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // Collect [Authorize] attributes from both controller class and action method
        var hasAuthorize =
            context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
                .OfType<AuthorizeAttribute>().Any() == true ||
            context.MethodInfo.GetCustomAttributes(true)
                .OfType<AuthorizeAttribute>().Any();

        var hasAllowAnonymous =
            context.MethodInfo.GetCustomAttributes(true)
                .OfType<AllowAnonymousAttribute>().Any();

        if (!hasAuthorize || hasAllowAnonymous)
            return;

        // Collect role requirements from [Authorize(Roles = "...")] for the description
        var roles = context.MethodInfo.GetCustomAttributes(true)
            .OfType<AuthorizeAttribute>()
            .Where(a => !string.IsNullOrEmpty(a.Roles))
            .SelectMany(a => a.Roles!.Split(','))
            .Select(r => r.Trim())
            .Distinct()
            .ToList();

        var roleNote = roles.Count > 0
            ? $"\n\n🔐 **Required roles:** `{string.Join("`, `", roles)}`"
            : "\n\n🔐 **Authentication required**";

        operation.Description = (operation.Description ?? string.Empty) + roleNote;

        // Attach JWT security requirement to this specific operation
        operation.Security =
        [
            new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id  = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            }
        ];
    }
}
