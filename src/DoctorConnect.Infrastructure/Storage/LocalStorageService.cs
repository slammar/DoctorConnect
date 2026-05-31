using DoctorConnect.Application.Interfaces;
using DoctorConnect.Infrastructure.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DoctorConnect.Infrastructure.Storage;

/// <summary>
/// File-system implementation of <see cref="IStorageService"/>.
///
/// Layout on disk:
///   {PhysicalBasePath}/{folder}/{yyyy}/{MM}/{guid}{ext}
///   e.g.  /var/app/wwwroot/uploads/avatars/2026/04/3fa85f64-5717-4562-b3fc-2c963f66afa6.jpg
///
/// Public URL:
///   {UrlBasePath}/{folder}/{yyyy}/{MM}/{guid}{ext}
///   e.g.  /uploads/avatars/2026/04/3fa85f64-5717-4562-b3fc-2c963f66afa6.jpg
///
/// Files are served by <c>app.UseStaticFiles()</c> mounted at <see cref="StorageOptions.UrlBasePath"/>.
/// </summary>
public sealed class LocalStorageService : IStorageService
{
    private readonly IOptions<StorageOptions> _options;
    private readonly ILogger<LocalStorageService> _logger;

    // MIME → extension mapping used when building the stored file name
    private static readonly Dictionary<string, string> MimeToExt = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"]     = ".jpg",
        ["image/png"]      = ".png",
        ["image/webp"]     = ".webp",
        ["application/pdf"] = ".pdf",
    };

    public LocalStorageService(IOptions<StorageOptions> options, ILogger<LocalStorageService> logger)
    {
        _options = options;
        _logger  = logger;
    }

    // ── SaveAsync ─────────────────────────────────────────────────────────────

    public async Task<string> SaveAsync(
        Stream stream,
        string originalFileName,
        string contentType,
        string folder,
        CancellationToken cancellationToken = default)
    {
        var opts = _options.Value;
        var ext  = ResolveExtension(contentType, originalFileName);

        // Year/month sub-folders keep directory listings manageable
        var now       = DateTime.UtcNow;
        var subFolder = Path.Combine(folder, now.Year.ToString(), now.Month.ToString("D2"));
        var fileName  = $"{Guid.NewGuid()}{ext}";

        var physicalDir  = Path.Combine(opts.PhysicalBasePath, subFolder);
        var physicalPath = Path.Combine(physicalDir, fileName);

        // Normalise separators for the URL (always forward-slash)
        var relativeUrl = $"{opts.UrlBasePath.TrimEnd('/')}/{subFolder.Replace('\\', '/')}/{fileName}";

        Directory.CreateDirectory(physicalDir);

        await using var fileStream = new FileStream(
            physicalPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81_920,
            useAsync: true);

        await stream.CopyToAsync(fileStream, cancellationToken);

        _logger.LogDebug(
            "Stored file: {PhysicalPath} ({Bytes} bytes) → {Url}",
            physicalPath, fileStream.Length, relativeUrl);

        return relativeUrl;
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    public Task DeleteAsync(string publicUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(publicUrl))
            return Task.CompletedTask;

        var opts        = _options.Value;
        var urlBase     = opts.UrlBasePath.TrimEnd('/');
        var relativeUrl = publicUrl.TrimStart('/');

        // Strip the URL base prefix to get the path relative to PhysicalBasePath
        var urlBaseStripped = urlBase.TrimStart('/');
        if (relativeUrl.StartsWith(urlBaseStripped, StringComparison.OrdinalIgnoreCase))
            relativeUrl = relativeUrl[urlBaseStripped.Length..].TrimStart('/');

        var physicalPath = Path.Combine(
            opts.PhysicalBasePath,
            relativeUrl.Replace('/', Path.DirectorySeparatorChar));

        // Canonicalise and ensure no path-traversal escape
        var canonicalBase = Path.GetFullPath(opts.PhysicalBasePath);
        var canonicalFile = Path.GetFullPath(physicalPath);

        if (!canonicalFile.StartsWith(canonicalBase, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "Path traversal attempt blocked — refusing to delete: {Path}", canonicalFile);
            return Task.CompletedTask;
        }

        if (!File.Exists(canonicalFile))
            return Task.CompletedTask;

        try
        {
            File.Delete(canonicalFile);
            _logger.LogDebug("Deleted file: {PhysicalPath}", canonicalFile);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not delete file: {PhysicalPath}", canonicalFile);
        }

        return Task.CompletedTask;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string ResolveExtension(string contentType, string originalFileName)
    {
        if (MimeToExt.TryGetValue(contentType, out var ext))
            return ext;

        // Fallback: use the original extension if MIME is unknown (should not happen after validation)
        var fallback = Path.GetExtension(originalFileName);
        return string.IsNullOrEmpty(fallback) ? ".bin" : fallback;
    }
}
