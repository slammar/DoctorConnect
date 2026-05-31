using DoctorConnect.Application.DTOs.Common;

namespace DoctorConnect.Application.Interfaces;

public interface IUploadService
{
    /// <summary>
    /// Validates, stores, and links a profile picture to <paramref name="userId"/>.
    /// Atomically replaces any previously stored avatar (old file is deleted from storage).
    /// </summary>
    /// <exception cref="DoctorConnect.Domain.Exceptions.ValidationException">
    ///   File format, size, or magic bytes are invalid.
    /// </exception>
    /// <exception cref="DoctorConnect.Domain.Exceptions.NotFoundException">
    ///   No user with <paramref name="userId"/> exists.
    /// </exception>
    Task<UploadResultDto> UploadAvatarAsync(
        Guid userId,
        FileUploadRequest file,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the user's current avatar from storage and clears <c>ProfilePictureUrl</c>.
    /// No-op when the user has no avatar.
    /// </summary>
    Task DeleteAvatarAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
