namespace DoctorConnect.Domain.Enums;

/// <summary>Predefined weekly schedule templates a doctor can apply in one click.</summary>
public enum ScheduleTemplate
{
    /// <summary>Monday–Friday, 08:00–17:00.</summary>
    StandardWorkweek = 0,

    /// <summary>Monday–Friday, 08:00–12:00 and 14:00–18:00 (split lunch break).</summary>
    SplitShift = 1,

    /// <summary>Saturday–Sunday, 09:00–13:00.</summary>
    WeekendClinic = 2,

    /// <summary>Monday–Saturday, 08:00–12:00.</summary>
    MorningOnly = 3,

    /// <summary>Monday–Friday, 17:00–21:00.</summary>
    EveningOnly = 4,
}
