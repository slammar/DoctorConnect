namespace DoctorConnect.Application.DTOs.Common;

/// <summary>Public home-page aggregate statistics.</summary>
public class HomeStatsDto
{
    public int DoctorCount { get; init; }
    public int PatientCount { get; init; }
    public int SpecialtyCount { get; init; }
    public int GovernorateCount { get; init; }
}
