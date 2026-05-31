using DoctorConnect.Application.DTOs.Doctors;
using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Application.Mapping;

/// <summary>
/// Static mapping helpers: Domain entities → Application DTOs.
/// No third-party mapping library required — all mappings are explicit.
/// </summary>
public static class DoctorMappings
{
    public static DoctorSummaryDto ToSummaryDto(
        this Doctor d,
        double? userLat = null,
        double? userLng = null) => new()
    {
        Id                = d.Id,
        FullName          = d.User.FullName,
        Speciality        = d.Specialty.NameFr,
        SpecialtyId       = d.SpecialtyId,
        LicenseNumber     = d.LicenseNumber,
        City              = d.City,
        ClinicName        = d.ClinicName,
        ConsultationFee   = d.ConsultationFee,
        AverageRating     = (double)d.Rating,
        IsVerified        = d.IsVerified,
        IsAvailable       = d.IsAvailable,
        SubscriptionTier  = d.SubscriptionTier.ToString(),
        ProfilePictureUrl = d.User.ProfilePictureUrl,
        Bio               = d.Biography,
        YearsOfExperience = d.YearsOfExperience,
        DistanceKm        = HaversineKm(d.Latitude, d.Longitude, userLat, userLng),
    };

    /// <summary>
    /// Haversine great-circle distance in km, rounded to one decimal.
    /// Returns null when any coordinate is missing.
    /// </summary>
    private static double? HaversineKm(
        double? lat1, double? lng1,
        double? lat2, double? lng2)
    {
        if (lat1 is null || lng1 is null || lat2 is null || lng2 is null) return null;

        const double R       = 6371.0;
        const double deg2rad = Math.PI / 180.0;

        var dLat = (lat1.Value - lat2.Value) * deg2rad;
        var dLng = (lng1.Value - lng2.Value) * deg2rad;

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(lat2.Value * deg2rad) * Math.Cos(lat1.Value * deg2rad)
              * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);

        return Math.Round(R * 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a)), 1);
    }

    public static DoctorDetailDto ToDetailDto(this Doctor d) => new()
    {
        Id                          = d.Id,
        UserId                      = d.UserId,
        FullName                    = d.User.FullName,
        Speciality                  = d.Specialty.NameFr,
        SpecialtyId                 = d.SpecialtyId,
        LicenseNumber               = d.LicenseNumber,
        City                        = d.City,
        ClinicName                  = d.ClinicName,
        ConsultationFee             = d.ConsultationFee,
        AverageRating               = (double)d.Rating,
        IsVerified                  = d.IsVerified,
        IsAvailable                 = d.IsAvailable,
        SubscriptionTier            = d.SubscriptionTier.ToString(),
        ProfilePictureUrl           = d.User.ProfilePictureUrl,
        Bio                         = d.Biography,
        YearsOfExperience           = d.YearsOfExperience,
        PhoneNumber                 = d.User.PhoneNumber,
        Address                     = d.ClinicAddress,
        TotalReviews                = d.TotalReviews,
        ConsultationDurationMinutes = d.ConsultationDurationMinutes,
        WorkingHours                = d.Availabilities
            .Select(a => a.ToAvailabilityDto(d.ConsultationDurationMinutes))
            .ToList(),
        TodayAvailableSlots         = [],   // computed fresh by DoctorService
    };

    public static DoctorAvailabilityDto ToAvailabilityDto(
        this DoctorAvailability a,
        int slotDurationMinutes) => new()
    {
        Id                  = a.Id,
        DayOfWeek           = (int)a.DayOfWeek,
        StartTime           = a.StartTime.ToString("HH:mm"),
        EndTime             = a.EndTime.ToString("HH:mm"),
        SlotDurationMinutes = slotDurationMinutes,
        IsActive            = a.IsActive,
    };

    public static SpecialtyDto ToDto(this Specialty s, int doctorCount = 0) => new()
    {
        Id          = s.Id,
        Code        = s.Code,
        NameFr      = s.NameFr,
        NameAr      = s.NameAr,
        IconUrl     = s.IconUrl,
        DoctorCount = doctorCount,
    };

    public static BlockedTimeDto ToDto(this BlockedTime bt) => new()
    {
        Id        = bt.Id,
        DoctorId  = bt.DoctorId,
        StartUtc  = bt.StartUtc,
        EndUtc    = bt.EndUtc,
        Reason    = bt.Reason,
        CreatedAt = bt.CreatedAt,
    };
}
