using Bluent.PuyaStudio.Models;

namespace Bluent.PuyaStudio.Services;

public interface IUserPreferencesStore
{
    Task<UserUiPreferences?> LoadAsync(string userId, CancellationToken cancellationToken = default);
    Task SaveAsync(string userId, UserUiPreferences preferences, CancellationToken cancellationToken = default);
}
