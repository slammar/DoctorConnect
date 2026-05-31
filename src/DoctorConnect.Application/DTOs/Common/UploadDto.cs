namespace DoctorConnect.Application.DTOs.Common;

/// <summary>Payload sent to the upload service (replaces IFormFile in the Application layer).</summary>
public sealed class FileUploadRequest
{
    /// <summary>Raw byte stream. Position must be at 0 when passed to the service.</summary>
    public required Stream Content { get; init; }

    /// <summary>Original file name as provided by the client.</summary>
    public required string FileName { get; init; }

    /// <summary>MIME type declared by the client (verified against magic bytes in the service).</summary>
    public required string ContentType { get; init; }

    /// <summary>Total byte length of the stream.</summary>
    public required long Length { get; init; }
}

/// <summary>Response returned after a successful file upload.</summary>
public sealed class UploadResultDto
{
    /// <summary>Public URL to retrieve the uploaded file (e.g. /uploads/avatars/2026/04/abc.jpg).</summary>
    public string Url { get; init; } = string.Empty;

    /// <summary>Sanitized file name stored on disk (GUID-based).</summary>
    public string FileName { get; init; } = string.Empty;

    /// <summary>File size in bytes.</summary>
    public long SizeBytes { get; init; }

    /// <summary>Detected MIME type (validated via magic bytes).</summary>
    public string ContentType { get; init; } = string.Empty;
}
