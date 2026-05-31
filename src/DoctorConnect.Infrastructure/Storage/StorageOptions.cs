namespace DoctorConnect.Infrastructure.Storage;

/// <summary>
/// Configuration for the local file-system storage backend.
/// Physical path is resolved to an absolute path at startup via
/// <c>PostConfigure&lt;IWebHostEnvironment&gt;</c> in <c>ServiceCollectionExtensions</c>.
/// </summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Absolute path to the root upload directory on disk.
    /// Configured at startup relative to <c>WebRootPath</c> (e.g. "uploads" → "{wwwroot}/uploads").
    /// </summary>
    public string PhysicalBasePath { get; set; } = "uploads";

    /// <summary>
    /// URL prefix used when building public file URLs.
    /// Must match the <c>app.UseStaticFiles()</c> request path.
    /// </summary>
    public string UrlBasePath { get; set; } = "/uploads";
}
