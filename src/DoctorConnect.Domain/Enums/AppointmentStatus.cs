namespace DoctorConnect.Domain.Enums;

public enum AppointmentStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2,
    Completed = 3,
    NoShow = 4,
    Rescheduled = 5
}

public enum Gender
{
    Male = 0,
    Female = 1
}

public enum UserRole
{
    Patient = 0,
    Doctor = 1,
    Admin = 2,
    Staff = 3
}

/// <summary>
/// Subscription tier stored as INT in the database.
/// Controls feature access for doctor accounts.
/// </summary>
public enum SubscriptionTier
{
    Free = 0,
    Basic = 1,
    Premium = 2,
    Enterprise = 3
}

public enum NotificationType
{
    AppointmentCreated = 0,
    AppointmentReminder = 1,
    AppointmentCancelled = 2,
    AppointmentRescheduled = 3,
    AppointmentCompleted = 4,
    AppointmentConfirmed = 5,
    DoctorPendingVerification = 6
}

public enum NotificationChannel
{
    SMS = 0,
    Email = 1,
    InApp = 2,
    Push = 3
}

public enum BlockType
{
    Vacation = 0,
    Conference = 1,
    Emergency = 2,
    Other = 3
}

public enum DocumentType
{
    Prescription = 0,
    LabResult = 1,
    Radiology = 2,
    Insurance = 3,
    Other = 4
}

public enum Language
{
    French = 0,
    Arabic = 1
}
