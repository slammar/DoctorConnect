namespace DoctorConnect.Application.DTOs.Common;

/// <summary>
/// Generic paginated result wrapper.
/// Pagination metadata is also returned in response headers
/// <c>X-Total-Count</c> and <c>X-Total-Pages</c>.
/// </summary>
/// <typeparam name="T">Item type</typeparam>
public class PagedResultDto<T>
{
    /// <summary>Current page items.</summary>
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>Total number of items matching the query (before pagination).</summary>
    /// <example>87</example>
    public int TotalCount { get; init; }

    /// <summary>Current page number (1-based).</summary>
    /// <example>1</example>
    public int Page { get; init; }

    /// <summary>Requested page size.</summary>
    /// <example>10</example>
    public int PageSize { get; init; }

    /// <summary>Total number of pages.</summary>
    /// <example>9</example>
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

    /// <summary>Whether there is a next page.</summary>
    /// <example>true</example>
    public bool HasNextPage => Page < TotalPages;

    /// <summary>Whether there is a previous page.</summary>
    /// <example>false</example>
    public bool HasPreviousPage => Page > 1;

    public static PagedResultDto<T> Create(IReadOnlyList<T> items, int totalCount, int page, int pageSize)
        => new() { Items = items, TotalCount = totalCount, Page = page, PageSize = pageSize };
}

/// <summary>
/// Standard API response envelope used by all endpoints.
/// On error, <c>data</c> is null and <c>errors</c> may contain field-level validation details.
/// </summary>
/// <typeparam name="T">Payload type (null on error responses)</typeparam>
public class ApiResponse<T>
{
    /// <summary>Whether the operation succeeded.</summary>
    /// <example>true</example>
    public bool Success { get; init; }

    /// <summary>Human-readable message (success confirmation or error summary).</summary>
    /// <example>Appointment booked successfully.</example>
    public string? Message { get; init; }

    /// <summary>Response payload. Null on error.</summary>
    public T? Data { get; init; }

    /// <summary>
    /// Field-level validation errors, keyed by field name.
    /// Only present when <c>success</c> is false and the error is a validation error.
    /// </summary>
    /// <example>{ "email": ["Email is required.", "Invalid email format."] }</example>
    public IDictionary<string, string[]>? Errors { get; init; }

    public static ApiResponse<T> Ok(T data, string? message = null)
        => new() { Success = true, Data = data, Message = message };

    public static ApiResponse<T> Fail(string message, IDictionary<string, string[]>? errors = null)
        => new() { Success = false, Message = message, Errors = errors };
}
