namespace DoctorConnect.Domain.Enums;

/// <summary>Sort order for the doctor search endpoint.</summary>
public enum DoctorSortBy
{
    /// <summary>Sort by average rating, highest first (default).</summary>
    Rating = 0,

    /// <summary>
    /// Sort by distance from the caller's coordinates, nearest first.
    /// Requires <c>latitude</c> and <c>longitude</c> query parameters;
    /// falls back to Rating when either is absent.
    /// </summary>
    Distance = 1,

    /// <summary>Sort by consultation fee, lowest first.</summary>
    Fee = 2,
}
