namespace DoctorConnect.Application.Interfaces;

public interface ISystemSettingsService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task<string?> GetRawAsync(string key, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, IReadOnlyList<SystemSettingDto>>> GetAllGroupedAsync(CancellationToken cancellationToken = default);
    Task SetAsync(string key, string? value, Guid updatedBy, CancellationToken cancellationToken = default);
    Task BulkSetAsync(IEnumerable<(string Key, string? Value)> updates, Guid updatedBy, CancellationToken cancellationToken = default);
}

public sealed class SystemSettingDto
{
    public string  Key         { get; init; } = null!;
    public string? Value       { get; init; }
    public string  Category    { get; init; } = null!;
    public string  DataType    { get; init; } = null!;
    public string? Description { get; init; }
    public DateTime UpdatedAt  { get; init; }
}
