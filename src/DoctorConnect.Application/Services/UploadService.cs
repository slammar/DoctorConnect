using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Application.Services;

/// <summary>
/// Handles avatar image validation, storage, and database linking.
///
/// Validation pipeline (defense-in-depth):
///   1. Size limit   — rejects files exceeding <see cref="MaxFileSizeBytes"/> before reading the body.
///   2. Magic bytes  — reads the first 12 bytes to confirm the declared MIME type.
///   3. Extension    — derived from magic bytes, not from the client-supplied name.
/// </summary>
public class UploadService : IUploadService
{
    // ── Constants ─────────────────────────────────────────────────────────────
    private const long   MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
    private const string AvatarFolder     = "avatars";

    // Magic-byte signatures
    private static readonly byte[] JpegMagic = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngMagic  = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] WebpRiff  = [0x52, 0x49, 0x46, 0x46]; // "RIFF"
    private static readonly byte[] WebpMarker= [0x57, 0x45, 0x42, 0x50]; // "WEBP"

    private readonly IUnitOfWork    _uow;
    private readonly IStorageService _storage;
    private readonly ILogger<UploadService> _logger;

    public UploadService(
        IUnitOfWork uow,
        IStorageService storage,
        ILogger<UploadService> logger)
    {
        _uow     = uow;
        _storage = storage;
        _logger  = logger;
    }

    // ── UploadAvatarAsync ─────────────────────────────────────────────────────

    public async Task<UploadResultDto> UploadAvatarAsync(
        Guid userId,
        FileUploadRequest file,
        CancellationToken cancellationToken = default)
    {
        // 1. Size guard (before reading anything into memory)
        if (file.Length == 0)
            ThrowValidation("file", "Le fichier est vide.");

        if (file.Length > MaxFileSizeBytes)
            ThrowValidation("file",
                $"Le fichier dépasse la taille maximale autorisée de {MaxFileSizeBytes / (1024 * 1024)} Mo.");

        // 2. Magic-byte validation — read first 12 bytes then reset
        var (isValid, detectedMime, detectedExt) = await DetectImageTypeAsync(file.Content, cancellationToken);
        if (!isValid)
            ThrowValidation("file", "Seuls les formats JPEG, PNG et WebP sont acceptés.");

        // Reset stream to beginning after signature read
        file.Content.Seek(0, SeekOrigin.Begin);

        // 3. Load user — fail fast before writing any bytes to disk
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        // 4. Persist to storage
        var publicUrl = await _storage.SaveAsync(
            file.Content,
            file.FileName,
            detectedMime,
            AvatarFolder,
            cancellationToken);

        // 5. Delete old avatar AFTER the new file is safely on disk (no partial state)
        var oldUrl = user.ProfilePictureUrl;
        if (!string.IsNullOrEmpty(oldUrl) && oldUrl != publicUrl)
        {
            try { await _storage.DeleteAsync(oldUrl, cancellationToken); }
            catch (Exception ex)
            {
                // Non-fatal: orphaned files are cleaned up by a maintenance job
                _logger.LogWarning(ex,
                    "Failed to delete old avatar for UserId={UserId}: {OldUrl}", userId, oldUrl);
            }
        }

        // 6. Persist URL to database (AsTracking so EF detects the change)
        var trackedUser = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        trackedUser.ProfilePictureUrl = publicUrl;
        trackedUser.UpdatedBy = userId.ToString();
        trackedUser.UpdatedAt = DateTime.UtcNow;

        _uow.Users.Update(trackedUser);
        await _uow.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Avatar uploaded for UserId={UserId}: {Url} ({Bytes} bytes, {Mime})",
            userId, publicUrl, file.Length, detectedMime);

        return new UploadResultDto
        {
            Url         = publicUrl,
            FileName    = Path.GetFileName(publicUrl),
            SizeBytes   = file.Length,
            ContentType = detectedMime,
        };
    }

    // ── DeleteAvatarAsync ─────────────────────────────────────────────────────

    public async Task DeleteAvatarAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (string.IsNullOrEmpty(user.ProfilePictureUrl))
            return; // nothing to delete

        var urlToDelete = user.ProfilePictureUrl;

        // Clear DB reference first so the URL is no longer exposed even if disk delete lags
        user.ProfilePictureUrl = null;
        user.UpdatedBy = userId.ToString();
        user.UpdatedAt = DateTime.UtcNow;
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        try { await _storage.DeleteAsync(urlToDelete, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Avatar DB reference cleared but disk delete failed for UserId={UserId}: {Url}",
                userId, urlToDelete);
        }

        _logger.LogInformation("Avatar deleted for UserId={UserId}", userId);
    }

    // ── Magic-byte helpers ────────────────────────────────────────────────────

    /// <summary>
    /// Reads the first 12 bytes from <paramref name="stream"/> (position is NOT reset).
    /// Returns the detected MIME type and file extension, or an invalid result.
    /// </summary>
    private static async Task<(bool IsValid, string Mime, string Ext)> DetectImageTypeAsync(
        Stream stream,
        CancellationToken cancellationToken)
    {
        const int HeaderSize = 12;
        var header = new byte[HeaderSize];
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, HeaderSize), cancellationToken);

        if (bytesRead < 3)
            return (false, string.Empty, string.Empty);

        // JPEG: FF D8 FF
        if (StartsWith(header, bytesRead, JpegMagic))
            return (true, "image/jpeg", ".jpg");

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (bytesRead >= PngMagic.Length && StartsWith(header, bytesRead, PngMagic))
            return (true, "image/png", ".png");

        // WebP: RIFF????WEBP (bytes 0-3 = "RIFF", bytes 8-11 = "WEBP")
        if (bytesRead >= HeaderSize
            && StartsWith(header, bytesRead, WebpRiff)
            && header[8] == WebpMarker[0]
            && header[9] == WebpMarker[1]
            && header[10] == WebpMarker[2]
            && header[11] == WebpMarker[3])
        {
            return (true, "image/webp", ".webp");
        }

        return (false, string.Empty, string.Empty);
    }

    private static bool StartsWith(byte[] buffer, int available, byte[] signature)
    {
        if (available < signature.Length) return false;
        for (var i = 0; i < signature.Length; i++)
            if (buffer[i] != signature[i]) return false;
        return true;
    }

    private static void ThrowValidation(string field, string message)
    {
        throw new ValidationException(
            new Dictionary<string, string[]> { [field] = [message] });
    }
}
