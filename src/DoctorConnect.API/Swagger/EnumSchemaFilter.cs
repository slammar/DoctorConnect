using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DoctorConnect.API.Swagger;

/// <summary>
/// Enriches enum schemas with both numeric values AND names.
/// Default Swashbuckle only shows names (strings); this adds an x-enumNames
/// extension and appends descriptions so Angular developers know exact INT values.
///
/// Input:  Status (enum, string)
/// Output: Status — 0: Pending | 1: Confirmed | 2: Cancelled | 3: Completed | 4: NoShow | 5: Rescheduled
/// </summary>
public sealed class EnumSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (!context.Type.IsEnum)
            return;

        var enumValues = Enum.GetValues(context.Type);

        // Add x-enumNames extension consumed by openapi-generator Angular client
        var enumNames = new OpenApiArray();
        enumNames.AddRange(enumValues.Cast<object>()
            .Select(v => new OpenApiString(v.ToString()!)));
        schema.Extensions["x-enumNames"] = enumNames;

        // Add x-enumValues for numeric mapping
        var enumIntegers = new OpenApiArray();
        enumIntegers.AddRange(enumValues.Cast<object>()
            .Select(v => new OpenApiInteger(Convert.ToInt32(v))));
        schema.Extensions["x-enumValues"] = enumIntegers;

        // Rewrite description to include the value map — visible in Swagger UI
        var lines = enumValues.Cast<object>()
            .Select(v => $"`{Convert.ToInt32(v)}` = **{v}**");

        schema.Description = (string.IsNullOrEmpty(schema.Description) ? string.Empty : schema.Description + "\n\n")
            + string.Join(" | ", lines);
    }
}
