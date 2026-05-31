namespace DoctorConnect.Domain.Exceptions;

public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}

public class NotFoundException : DomainException
{
    public NotFoundException(string entity, object key)
        : base("NOT_FOUND", $"{entity} with identifier '{key}' was not found.") { }
}

public class ConflictException : DomainException
{
    public ConflictException(string message)
        : base("CONFLICT", message) { }
}

public class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message)
        : base("BUSINESS_RULE_VIOLATION", message) { }
}

/// <summary>
/// Thrown when credentials are missing or invalid (authentication failure).
/// Maps to HTTP 401 Unauthorized.
/// </summary>
public class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message = "Access denied.")
        : base("UNAUTHORIZED", message) { }
}

/// <summary>
/// Thrown when an authenticated user lacks permission to perform an action
/// on a specific resource (authorization / ownership failure).
/// Maps to HTTP 403 Forbidden.
/// </summary>
public class ForbiddenException : DomainException
{
    public ForbiddenException(string message = "You do not have permission to perform this action.")
        : base("FORBIDDEN", message) { }
}

public class ValidationException : DomainException
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException(IDictionary<string, string[]> errors)
        : base("VALIDATION_ERROR", "One or more validation errors occurred.")
    {
        Errors = errors;
    }
}
