using System.Text.Json;
using Bluent.PuyaStudio.Models;
using Microsoft.JSInterop;

namespace Bluent.PuyaStudio.Services;

public sealed class LocalStorageUserPreferencesStore(IJSRuntime js) : IUserPreferencesStore
{
    private const string KeyPrefix = "puyastudio.prefs.v1.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public async Task<UserUiPreferences?> LoadAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var raw = await js.InvokeAsync<string?>("puyaStudio.getItem", cancellationToken, BuildKey(userId));
            if (string.IsNullOrWhiteSpace(raw))
                return null;

            return JsonSerializer.Deserialize<UserUiPreferences>(raw, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public async Task SaveAsync(string userId, UserUiPreferences preferences, CancellationToken cancellationToken = default)
    {
        try
        {
            var raw = JsonSerializer.Serialize(preferences, JsonOptions);
            await js.InvokeVoidAsync("puyaStudio.setItem", cancellationToken, BuildKey(userId), raw);
        }
        catch
        {
            // Ignore storage errors (private mode, quota, or prerender)
        }
    }

    private static string BuildKey(string userId)
    {
        var normalized = string.IsNullOrWhiteSpace(userId) ? "default" : userId.Trim().ToLowerInvariant();
        return $"{KeyPrefix}{normalized}";
    }
}
