using System.Text.Json.Serialization;
using Bluent.UI.Components;

namespace Bluent.PuyaStudio.Models;

public sealed class UserUiPreferences
{
    public int Version { get; set; } = 1;
    public string? Theme { get; set; }
    public ProjectsViewPreferences Projects { get; set; } = new();
    public Dictionary<string, DockAreaPreferences> Docks { get; set; } = new(StringComparer.Ordinal)
    {
        ["explorer"] = new DockAreaPreferences
        {
            Mode = DockMode.Pinned,
            IsOpen = true,
            PinnedSize = 250,
            FloatingSize = 280
        },
        ["workbench"] = new DockAreaPreferences
        {
            Mode = DockMode.Pinned,
            IsOpen = true,
            PinnedSize = 165,
            FloatingSize = 220
        }
    };
    public Dictionary<string, string> PanelPlacements { get; set; } = new(StringComparer.Ordinal)
    {
        ["explorer"] = "explorer",
        ["config"] = "explorer",
        ["workbench"] = "workbench"
    };
    public int BottomWorkbenchTabIndex { get; set; }
}

public sealed class ProjectsViewPreferences
{
    public string ViewMode { get; set; } = "List";
    public string SortBy { get; set; } = "modified";
    public int FilterTabIndex { get; set; }
}

public sealed class DockAreaPreferences
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public DockMode Mode { get; set; } = DockMode.Pinned;

    public bool IsOpen { get; set; } = true;
    public int? PinnedSize { get; set; }
    public int? FloatingSize { get; set; }

    public int? GetSize(DockMode mode) => mode == DockMode.Floating ? FloatingSize : PinnedSize;

    public void SetSize(DockMode mode, int size)
    {
        if (mode == DockMode.Floating)
            FloatingSize = size;
        else
            PinnedSize = size;
    }
}
