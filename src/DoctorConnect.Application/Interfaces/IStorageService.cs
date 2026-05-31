namespace DoctorConnect.Application.Interfaces;

/// <summary>
/// Abstraction for binary file storage.
/// Swap implementations for local disk, Azure Blob, S3, etc.
/// </summary>
public interface IStorageService
{
    /// <summary>
    /// Persists a stream to the given sub-folder and returns the public URL
    /// (e.g. <c>/uploads/avatars/2026/04/3fa85f64.jpg</c>).
    /// The caller is responsible for resetting <paramref name="stream"/> to position 0 before calling.
    /// </summary>
    Task<string> SaveAsync(
        Stream stream,
        string originalFileName,
        string contentType,
        string folder,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a previously stored file identified by its public URL.
    /// Silently ignores non-existent files to make delete idempotent.
    /// </summary>
    Task DeleteAsync(string publicUrl, CancellationToken cancellationToken = default);
}
