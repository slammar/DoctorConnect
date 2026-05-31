using System.Text;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/admin/reports")]
[Produces("application/json")]
[Tags("Admin - Reports")]
[Authorize(Roles = "Admin")]
public class AdminReportsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AdminReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Export appointments as CSV for a date range.</summary>
    [HttpGet("appointments/csv")]
    [Produces("text/csv")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> AppointmentsCsv(
        [FromQuery] DateTime? from     = null,
        [FromQuery] DateTime? to       = null,
        CancellationToken cancellationToken = default)
    {
        var start = from ?? DateTime.UtcNow.AddDays(-30);
        var end   = to   ?? DateTime.UtcNow;

        var raw = await _context.Appointments
            .IgnoreQueryFilters()
            .Where(a => !a.IsDeleted && a.CreatedAt >= start && a.CreatedAt <= end)
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("ID,Date,Heure début,Heure fin,Statut,Patient,Email patient,Médecin,Spécialité,Honoraires,Payé,Type,Créé le");

        foreach (var a in raw)
        {
            sb.AppendLine(string.Join(",",
                CsvEscape(a.Id.ToString()),
                CsvEscape(a.AppointmentDate.ToString("yyyy-MM-dd")),
                CsvEscape(a.StartTime.ToString("HH:mm")),
                CsvEscape(a.EndTime.ToString("HH:mm")),
                CsvEscape(a.Status.ToString()),
                CsvEscape(a.Patient.FirstName + " " + a.Patient.LastName),
                CsvEscape(a.Patient.Email ?? ""),
                CsvEscape("Dr. " + a.Doctor.User.FirstName + " " + a.Doctor.User.LastName),
                CsvEscape(a.Doctor.Specialty?.NameFr ?? ""),
                CsvEscape(a.Fee.HasValue ? a.Fee.Value.ToString("F2") : ""),
                CsvEscape(a.IsPaid ? "Oui" : "Non"),
                CsvEscape(a.IsVirtual ? "Virtuel" : "Présentiel"),
                CsvEscape(a.CreatedAt.ToString("yyyy-MM-dd HH:mm"))));
        }

        var bytes    = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"appointments_{start:yyyyMMdd}_{end:yyyyMMdd}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    /// <summary>Export users as CSV.</summary>
    [HttpGet("users/csv")]
    [Produces("text/csv")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> UsersCsv(
        [FromQuery] string? role = null,
        CancellationToken cancellationToken = default)
    {
        var q = _context.Users.IgnoreQueryFilters().Where(u => !u.IsDeleted).AsQueryable();

        if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<UserRole>(role, true, out var parsedRole))
            q = q.Where(u => u.Role == parsedRole);

        var raw = await q
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("ID,Nom,Email,Téléphone,Rôle,Statut,Email vérifié,Inscrit le");

        foreach (var u in raw)
        {
            sb.AppendLine(string.Join(",",
                CsvEscape(u.Id.ToString()),
                CsvEscape(u.FirstName + " " + u.LastName),
                CsvEscape(u.Email ?? ""),
                CsvEscape(u.PhoneNumber ?? ""),
                CsvEscape(u.Role.ToString()),
                CsvEscape(u.IsActive ? "Actif" : "Inactif"),
                CsvEscape(u.IsEmailVerified ? "Oui" : "Non"),
                CsvEscape(u.CreatedAt.ToString("yyyy-MM-dd HH:mm"))));
        }

        var bytes    = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"users_{DateTime.UtcNow:yyyyMMdd}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    private static string CsvEscape(string value)
        => value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}
