using Bluent.PuyaStudio.Models;
using Bluent.UI.Components;

namespace Bluent.PuyaStudio.Services;

public sealed class UserPreferencesService(IUserPreferencesStore store) : IAsyncDisposable
{
    private const int SaveDebounceMs = 250;

    private static readonly HashSet<string> ValidViewModes = new(StringComparer.Ordinal) { "List", "Grid" };
    private static readonly HashSet<string> ValidSortOptions = new(StringComparer.Ordinal) { "modified", "name", "members" };
    private static readonly HashSet<string> ValidDockNames = new(StringComparer.Ordinal) { "explorer", "workbench" };

    private string _userId = "a-rahimi";
    private CancellationTokenSource? _saveCts;
    private bool _isDirty;

    public event Action? Changed;

    public UserUiPreferences Current { get; private set; } = new();
    public bool IsLoaded { get; private set; }

    public async Task EnsureLoadedAsync(string userId)
    {
        var normalizedUser = string.IsNullOrWhiteSpace(userId) ? "default" : userId.Trim();
        if (IsLoaded && string.Equals(_userId, normalizedUser, StringComparison.Ordinal))
            return;

        _userId = normalizedUser;
        var loaded = await store.LoadAsync(_userId);
        Current = Normalize(loaded);
        IsLoaded = true;
        Changed?.Invoke();
    }

    public void SetTheme(string mode)
    {
        if (string.Equals(Current.Theme, mode, StringComparison.OrdinalIgnoreCase))
            return;

        Current.Theme = mode;
        ScheduleSave();
        Changed?.Invoke();
    }

    public void SetProjectsViewMode(string viewMode)
    {
        if (!ValidViewModes.Contains(viewMode) ||
            string.Equals(Current.Projects.ViewMode, viewMode, StringComparison.Ordinal))
            return;

        Current.Projects.ViewMode = viewMode;
        ScheduleSave();
        Changed?.Invoke();
    }

    public void SetProjectsSortBy(string sortBy)
    {
        if (!ValidSortOptions.Contains(sortBy) ||
            string.Equals(Current.Projects.SortBy, sortBy, StringComparison.Ordinal))
            return;

        Current.Projects.SortBy = sortBy;
        ScheduleSave();
        Changed?.Invoke();
    }

    public void SetProjectsFilterTabIndex(int tabIndex)
    {
        var clamped = Math.Clamp(tabIndex, 0, 2);
        if (Current.Projects.FilterTabIndex == clamped)
            return;

        Current.Projects.FilterTabIndex = clamped;
        ScheduleSave();
        Changed?.Invoke();
    }

    public void SetBottomWorkbenchTabIndex(int tabIndex)
    {
        var clamped = Math.Clamp(tabIndex, 0, 2);
        if (Current.BottomWorkbenchTabIndex == clamped)
            return;

        Current.BottomWorkbenchTabIndex = clamped;
        ScheduleSave();
        Changed?.Invoke();
    }

    public DockAreaPreferences GetDock(string dockName)
    {
        if (!Current.Docks.TryGetValue(dockName, out var pref))
        {
            pref = CreateDefaultDock(dockName);
            Current.Docks[dockName] = pref;
        }

        return pref;
    }

    public void SetDockMode(string dockName, DockMode mode)
    {
        var dock = GetDock(dockName);
        if (dock.Mode == mode)
            return;

        dock.Mode = mode;
        ScheduleSave();
        Changed?.Invoke();
    }

    public void SetDockOpen(string dockName, bool isOpen)
    {
        var dock = GetDock(dockName);
        if (dock.IsOpen == isOpen)
            return;

        dock.IsOpen = isOpen;
        ScheduleSave();
    }

    public void SetDockSize(string dockName, DockMode mode, int size)
    {
        var clamped = ClampDockSize(dockName, size);
        var dock = GetDock(dockName);
        if (dock.GetSize(mode) == clamped)
            return;

        dock.SetSize(mode, clamped);
        ScheduleSave();
    }

    public string GetPanelDock(string panelKey, string defaultDockName)
    {
        if (Current.PanelPlacements.TryGetValue(panelKey, out var dockName) &&
            ValidDockNames.Contains(dockName))
        {
            return dockName;
        }

        Current.PanelPlacements[panelKey] = defaultDockName;
        return defaultDockName;
    }

    public void SetPanelDock(string panelKey, string dockName)
    {
        if (!ValidDockNames.Contains(dockName))
            return;

        if (Current.PanelPlacements.TryGetValue(panelKey, out var existing) &&
            string.Equals(existing, dockName, StringComparison.Ordinal))
            return;

        Current.PanelPlacements[panelKey] = dockName;
        ScheduleSave();
    }

    private void ScheduleSave()
    {
        _isDirty = true;
        _saveCts?.Cancel();
        _saveCts?.Dispose();
        var cts = new CancellationTokenSource();
        _saveCts = cts;
        _ = DebouncedSaveAsync(cts.Token);
    }

    private async Task DebouncedSaveAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(SaveDebounceMs, token);
            if (token.IsCancellationRequested)
                return;

            _isDirty = false;
            await store.SaveAsync(_userId, Current, token);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer change
        }
    }

    private static UserUiPreferences Normalize(UserUiPreferences? loaded)
    {
        var prefs = loaded ?? new UserUiPreferences();

        prefs.Projects ??= new ProjectsViewPreferences();
        if (!ValidViewModes.Contains(prefs.Projects.ViewMode))
            prefs.Projects.ViewMode = "List";
        if (!ValidSortOptions.Contains(prefs.Projects.SortBy))
            prefs.Projects.SortBy = "modified";
        prefs.Projects.FilterTabIndex = Math.Clamp(prefs.Projects.FilterTabIndex, 0, 2);

        prefs.BottomWorkbenchTabIndex = Math.Clamp(prefs.BottomWorkbenchTabIndex, 0, 2);

        var docks = new Dictionary<string, DockAreaPreferences>(StringComparer.Ordinal);
        if (prefs.Docks is not null)
        {
            foreach (var (key, value) in prefs.Docks)
            {
                if (ValidDockNames.Contains(key) && value is not null)
                {
                    if (value.PinnedSize.HasValue)
                        value.PinnedSize = ClampDockSize(key, value.PinnedSize.Value);
                    if (value.FloatingSize.HasValue)
                        value.FloatingSize = ClampDockSize(key, value.FloatingSize.Value);
                    docks[key] = value;
                }
            }
        }

        if (!docks.ContainsKey("explorer"))
            docks["explorer"] = CreateDefaultDock("explorer");
        if (!docks.ContainsKey("workbench"))
            docks["workbench"] = CreateDefaultDock("workbench");
        prefs.Docks = docks;

        var placements = new Dictionary<string, string>(StringComparer.Ordinal);
        if (prefs.PanelPlacements is not null)
        {
            foreach (var (key, value) in prefs.PanelPlacements)
            {
                if (ValidDockNames.Contains(value))
                    placements[key] = value;
            }
        }

        placements.TryAdd("explorer", "explorer");
        placements.TryAdd("config", "explorer");
        placements.TryAdd("workbench", "workbench");
        prefs.PanelPlacements = placements;

        return prefs;
    }

    private static DockAreaPreferences CreateDefaultDock(string dockName) => dockName switch
    {
        "workbench" => new DockAreaPreferences
        {
            Mode = DockMode.Pinned,
            IsOpen = true,
            PinnedSize = 165,
            FloatingSize = 220
        },
        _ => new DockAreaPreferences
        {
            Mode = DockMode.Pinned,
            IsOpen = true,
            PinnedSize = 250,
            FloatingSize = 280
        }
    };

    private static int ClampDockSize(string dockName, int size) => dockName switch
    {
        "explorer" => Math.Clamp(size, 220, 360),
        "workbench" => Math.Clamp(size, 120, 320),
        _ => Math.Max(size, 80)
    };

    public async ValueTask DisposeAsync()
    {
        _saveCts?.Cancel();
        _saveCts?.Dispose();
        _saveCts = null;

        if (_isDirty)
        {
            _isDirty = false;
            await store.SaveAsync(_userId, Current);
        }
    }
}
