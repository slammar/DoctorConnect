using System.Text.Json;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Infrastructure.Settings;

public sealed class SystemSettingsService : ISystemSettingsService
{
    private readonly ApplicationDbContext _context;
    private readonly ICacheService        _cache;
    private readonly ILogger<SystemSettingsService> _logger;

    private const string CachePrefix = "settings:";
    private const string AllCacheKey  = "settings:all";

    public SystemSettingsService(
        ApplicationDbContext context,
        ICacheService        cache,
        ILogger<SystemSettingsService> logger)
    {
        _context = context;
        _cache   = cache;
        _logger  = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var raw = await GetRawAsync(key, cancellationToken);
        if (raw is null) return default;
        try
        {
            if (typeof(T) == typeof(string)) return (T)(object)raw;
            if (typeof(T) == typeof(bool)   && bool.TryParse(raw,    out var b)) return (T)(object)b;
            if (typeof(T) == typeof(int)    && int.TryParse(raw,     out var i)) return (T)(object)i;
            if (typeof(T) == typeof(decimal) && decimal.TryParse(raw, out var d)) return (T)(object)d;
            return JsonSerializer.Deserialize<T>(raw);
        }
        catch { return default; }
    }

    public async Task<string?> GetRawAsync(string key, CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<string>(CachePrefix + key, cancellationToken);
        if (cached is not null) return cached;

        var setting = await _context.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == key, cancellationToken);

        if (setting?.Value is not null)
            await _cache.SetAsync(CachePrefix + key, setting.Value, TimeSpan.FromMinutes(10), cancellationToken);

        return setting?.Value;
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<SystemSettingDto>>> GetAllGroupedAsync(
        CancellationToken cancellationToken = default)
    {
        var settings = await _context.SystemSettings
            .AsNoTracking()
            .OrderBy(s => s.Category).ThenBy(s => s.Key)
            .ToListAsync(cancellationToken);

        return settings
            .GroupBy(s => s.Category)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<SystemSettingDto>)g.Select(s => new SystemSettingDto
                {
                    Key         = s.Key,
                    Value       = s.Value,
                    Category    = s.Category,
                    DataType    = s.DataType,
                    Description = s.Description,
                    UpdatedAt   = s.UpdatedAt,
                }).ToList());
    }

    public async Task SetAsync(string key, string? value, Guid updatedBy, CancellationToken cancellationToken = default)
    {
        var setting = await _context.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == key, cancellationToken);

        if (setting is null)
        {
            _logger.LogWarning("SystemSetting key '{Key}' not found — cannot update.", key);
            return;
        }

        setting.Value     = value;
        setting.UpdatedAt = DateTime.UtcNow;
        setting.UpdatedBy = updatedBy;

        _context.SystemSettings.Update(setting);
        await _context.SaveChangesAsync(cancellationToken);
        await _cache.RemoveAsync(CachePrefix + key, cancellationToken);
        await _cache.RemoveAsync(AllCacheKey, cancellationToken);
    }

    public async Task BulkSetAsync(
        IEnumerable<(string Key, string? Value)> updates,
        Guid updatedBy,
        CancellationToken cancellationToken = default)
    {
        var updateList = updates.ToList();
        var keys       = updateList.Select(u => u.Key).ToList();

        var settings = await _context.SystemSettings
            .Where(s => keys.Contains(s.Key))
            .ToListAsync(cancellationToken);

        foreach (var (key, value) in updateList)
        {
            var setting = settings.FirstOrDefault(s => s.Key == key);
            if (setting is null) continue;
            setting.Value     = value;
            setting.UpdatedAt = DateTime.UtcNow;
            setting.UpdatedBy = updatedBy;
        }

        await _context.SaveChangesAsync(cancellationToken);

        foreach (var (key, _) in updateList)
            await _cache.RemoveAsync(CachePrefix + key, cancellationToken);
        await _cache.RemoveAsync(AllCacheKey, cancellationToken);
    }
}
