using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TruckSimSaveStudio.Desktop;

/// <summary>A sidebar entry; Index is the position of its page in the content area.</summary>
public sealed record NavItem(string Label, string Glyph, string Group, int Index, string Hint)
{
    public override string ToString() => Label; // the name a screen reader says
}

public sealed partial class MainViewModel
{
    // Glyphs are code points of Segoe Fluent Icons.
    public NavItem[] Navigation { get; } =
    [
        Nav("Dashboard", 0xE80F, "NavWorkspace", 0),
        Nav("SaveManager", 0xE74E, "NavWorkspace", 1),
        Nav("QuickActions", 0xE945, "NavWorkspace", 2),
        Nav("CopySettings", 0xE8C8, "NavWorkspace", 16),
        Nav("Player", 0xE77B, "NavCompany", 3),
        Nav("Drivers", 0xE716, "NavCompany", 4),
        Nav("Recruits", 0xE8FA, "NavCompany", 18),
        Nav("Jobs", 0xE7BF, "NavCompany", 17),
        Nav("MapDiscovery", 0xE909, "NavWorld", 5),
        Nav("Cities", 0xE707, "NavWorld", 6),
        Nav("Garages", 0xEC08, "NavWorld", 7),
        Nav("Dealers", 0xE719, "NavWorld", 8),
        Nav("Agencies", 0xE8FA, "NavWorld", 9),
        Nav("Gps", 0xE81D, "NavWorld", 13),
        Nav("Position", 0xE819, "NavWorld", 14),
        Nav("Convoy", 0xE902, "NavWorld", 15),
        Nav("Trucks", 0xE804, "NavFleet", 10),
        Nav("Trailers", 0xE7B8, "NavFleet", 11),
        Nav("Settings", 0xE713, "NavApplication", 12),
    ];

    private static NavItem Nav(string key, int glyph, string group, int index) =>
        new(Loc.Get(key), ((char)glyph).ToString(), Loc.Get(group), index, Loc.Get("Hint" + key));

    public NavItem Header => Navigation.First(n => n.Index == Page);

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Header))] private int _page;
    [ObservableProperty] private bool _sidebarCollapsed = Settings.Current.SidebarCollapsed;

    public int ChangeCount => _changes.Count + (_loaded is not null && Current() != _loaded ? 1 : 0);

    public string WindowTitle => SelectedProfile is null
        ? Loc.Get("Title")
        : $"{Loc.Get("Title")} — {SelectedGame} — {SelectedProfile.Name}";

    public string Version => typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "";

    [RelayCommand]
    private void ToggleSidebar()
    {
        SidebarCollapsed = !SidebarCollapsed;
        Settings.Current.SidebarCollapsed = SidebarCollapsed;
        Settings.Current.Save();
    }
}
