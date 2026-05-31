using DoctorConnect.Application.DTOs.Appointments;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Domain.Enums;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DoctorConnect.API.Swagger.Examples;

/// <summary>
/// Injects concrete request/response example values into Swagger operations
/// for the Appointments resource. Angular clients rely on these for
/// code generation with openapi-generator.
/// </summary>
public sealed class AppointmentExamplesFilter : IOperationFilter
{
    // Reusable example payloads — static to avoid repeated allocation
    private static readonly OpenApiObject CreateRequestExample = new()
    {
        ["doctorId"]    = new OpenApiString("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
        ["scheduledAt"] = new OpenApiString("2026-04-20T09:00:00Z"),
        ["reason"]      = new OpenApiString("Consultation de suivi — douleur thoracique légère"),
        ["isFirstVisit"]= new OpenApiBoolean(false),
        ["isVirtual"]   = new OpenApiBoolean(false)
    };

    private static readonly OpenApiObject AppointmentDetailExample = new()
    {
        ["id"]             = new OpenApiString("a1b2c3d4-0000-0000-0000-000000000001"),
        ["scheduledAt"]    = new OpenApiString("2026-04-20T09:00:00Z"),
        ["endTime"]        = new OpenApiString("2026-04-20T09:30:00Z"),
        ["status"]         = new OpenApiString("Confirmed"),
        ["statusLabel"]    = new OpenApiString("Confirmed"),
        ["isVirtual"]      = new OpenApiBoolean(false),
        ["reason"]         = new OpenApiString("Consultation de suivi"),
        ["fee"]            = new OpenApiDouble(50.000),
        ["confirmedAt"]    = new OpenApiString("2026-04-15T14:00:00Z"),
        ["doctor"]         = new OpenApiObject
        {
            ["id"]               = new OpenApiString("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
            ["fullName"]         = new OpenApiString("Dr. Mehdi Trabelsi"),
            ["speciality"]       = new OpenApiString("Cardiologie"),
            ["clinicName"]       = new OpenApiString("Clinique Carthage"),
            ["city"]             = new OpenApiString("Tunis"),
            ["averageRating"]    = new OpenApiDouble(4.8)
        },
        ["patient"]        = new OpenApiObject
        {
            ["id"]          = new OpenApiString("b2c3d4e5-0000-0000-0000-000000000002"),
            ["fullName"]    = new OpenApiString("Amine Ben Salah"),
            ["phoneNumber"] = new OpenApiString("+216 22 123 456")
        }
    };

    private static readonly OpenApiObject CancelRequestExample = new()
    {
        ["reason"] = new OpenApiString("Indisponibilité imprévue — urgence familiale")
    };

    private static readonly OpenApiObject ErrorResponseExample = new()
    {
        ["success"]  = new OpenApiBoolean(false),
        ["code"]     = new OpenApiString("CONFLICT"),
        ["message"]  = new OpenApiString("This time slot is already booked. Please choose a different time."),
        ["traceId"]  = new OpenApiString("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01")
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var controllerName = context.MethodInfo.DeclaringType?.Name;
        if (controllerName != "AppointmentsController")
            return;

        var actionName = context.MethodInfo.Name;

        switch (actionName)
        {
            case "Create":
                InjectRequestExample(operation, CreateRequestExample);
                InjectResponseExample(operation, "201", AppointmentDetailExample, "Appointment booked");
                InjectResponseExample(operation, "409", ErrorResponseExample, "Time slot conflict");
                break;

            case "GetById":
                InjectResponseExample(operation, "200", AppointmentDetailExample, "Appointment details");
                break;

            case "Cancel":
                InjectRequestExample(operation, CancelRequestExample);
                break;
        }
    }

    private static void InjectRequestExample(OpenApiOperation operation, OpenApiObject example)
    {
        if (operation.RequestBody is null) return;

        foreach (var content in operation.RequestBody.Content.Values)
            content.Example = example;
    }

    private static void InjectResponseExample(
        OpenApiOperation operation,
        string statusCode,
        OpenApiObject example,
        string description)
    {
        if (!operation.Responses.TryGetValue(statusCode, out var response))
            return;

        foreach (var content in response.Content.Values)
            content.Example = example;
    }
}
