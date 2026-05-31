namespace DoctorConnect.Application.Interfaces;

public interface IAuditService
{
    Task LogAsync(
        string    action,
        string    entityType,
        string?   entityId      = null,
        object?   oldValue      = null,
        object?   newValue      = null,
        bool      isSuccess     = true,
        string?   errorMessage  = null,
        CancellationToken cancellationToken = default);
}
