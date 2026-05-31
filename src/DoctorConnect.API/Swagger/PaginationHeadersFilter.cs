using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DoctorConnect.API.Swagger;

/// <summary>
/// Marker attribute — decorate actions that return pagination response headers.
/// Swagger will then document X-Total-Count and X-Total-Pages on those responses.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ReturnsPaginationHeadersAttribute : Attribute { }

/// <summary>
/// Detects [ReturnsPaginationHeaders] on actions and documents the
/// X-Total-Count / X-Total-Pages response headers so Angular's HttpClient
/// interceptors can type-check them at generation time.
/// </summary>
public sealed class PaginationHeadersFilter : IOperationFilter
{
    private static readonly OpenApiHeader TotalCountHeader = new()
    {
        Description = "Total number of items matching the query (before pagination).",
        Schema      = new OpenApiSchema { Type = "integer", Format = "int32" }
    };

    private static readonly OpenApiHeader TotalPagesHeader = new()
    {
        Description = "Total number of pages given the requested page size.",
        Schema      = new OpenApiSchema { Type = "integer", Format = "int32" }
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var hasPaginationHeaders = context.MethodInfo
            .GetCustomAttributes(true)
            .OfType<ReturnsPaginationHeadersAttribute>()
            .Any();

        if (!hasPaginationHeaders)
            return;

        foreach (var response in operation.Responses.Values)
        {
            response.Headers ??= new Dictionary<string, OpenApiHeader>();
            response.Headers["X-Total-Count"] = TotalCountHeader;
            response.Headers["X-Total-Pages"]  = TotalPagesHeader;
        }
    }
}
