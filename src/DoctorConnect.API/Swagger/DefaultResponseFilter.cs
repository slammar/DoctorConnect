using DoctorConnect.Application.DTOs.Common;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DoctorConnect.API.Swagger;

/// <summary>
/// Injects standard error responses (401, 429, 500) on every secured operation
/// so Angular developers know the full response contract without repeating
/// [ProducesResponseType] on every single action.
/// </summary>
public sealed class DefaultResponseFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // 401 Unauthorized — only on operations that require auth
        var requiresAuth = operation.Security?.Count > 0;
        if (requiresAuth && !operation.Responses.ContainsKey("401"))
        {
            operation.Responses["401"] = new OpenApiResponse
            {
                Description = "**Unauthorized** — JWT token missing, expired, or invalid."
            };
        }

        // 429 Too Many Requests — present on all operations
        if (!operation.Responses.ContainsKey("429"))
        {
            operation.Responses["429"] = new OpenApiResponse
            {
                Description = "**Too Many Requests** — Rate limit exceeded. Retry after the `Retry-After` header value."
            };
        }

        // 500 Internal Server Error — present on all operations
        if (!operation.Responses.ContainsKey("500"))
        {
            operation.Responses["500"] = new OpenApiResponse
            {
                Description = "**Internal Server Error** — An unexpected error occurred. Contact support with the `traceId` from the response body."
            };
        }
    }
}
