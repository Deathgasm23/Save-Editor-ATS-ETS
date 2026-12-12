using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

// The route library and the waypoints of the loaded save.
public sealed partial class MainViewModel
{
    private static readonly string RoutesFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TruckSimSaveStudio", "routes.json");

    [ObservableProperty] private IReadOnlyList<Route> _routes = LoadLibrary(RoutesFile, Gps.ParseLibrary);
    [ObservableProperty] private Route? _selectedRoute;
    [ObservableProperty] private string _routeName = "";
    [ObservableProperty] private string _gpsSummary = "";

    public bool HasRoute => SelectedRoute is not null;
    public bool HasSave => _save is not null;

    // World coordinates are stored in 1/256 units.
    public IReadOnlyList<string> RoutePoints => SelectedRoute is not { } route ? [] :
    [
        .. route.Points.Select((p, i) => $"{i + 1}.   X {p.X / 256}   Z {p.Z / 256}"),
        .. route.Avoid.Select(p => $"{Loc.Get("GpsAvoid")}   X {p.X / 256}   Z {p.Z / 256}"),
    ];

    private string GameId => SelectedGame == Core.Profiles.Games[1] ? "ats" : "ets2";

    partial void OnSelectedRouteChanged(Route? value)
    {
        OnPropertyChanged(nameof(HasRoute));
        OnPropertyChanged(nameof(RoutePoints));
    }

    private void RefreshGps()
    {
        OnPropertyChanged(nameof(HasSave));
        GpsSummary = Loc.Get("ChooseSave");
        if (_save is null)
            return;
        try
        {
            var route = Gps.Read(_save.Document, "", GameId);
            GpsSummary = Loc.Get("GpsSummary", route.Points.Count, route.Avoid.Count);
        }
        catch (InvalidDataException e)
        {
            GpsSummary = Loc.Get("Error", e.Message);
        }
    }

    // A library that cannot be read is set aside, so that the next change does not overwrite it.
    private static IReadOnlyList<T> LoadLibrary<T>(string file, Func<string, IReadOnlyList<T>> parse)
    {
        try
        {
            return File.Exists(file) ? parse(File.ReadAllText(file)) : [];
        }
        catch (InvalidDataException)
        {
            File.Move(file, file + ".damaged", overwrite: true);
            return [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static void WriteLibrary(string file, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file + ".tmp", json);
        File.Move(file + ".tmp", file, overwrite: true);
    }

    private void Guard(Action work)
    {
        try
        {
            work();
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ExternalException)
        {
            Status = Loc.Get("Error", e.Message);
        }
    }

    private void Keep(IReadOnlyList<Route> routes, Route? selected, string message)
    {
        WriteLibrary(RoutesFile, Gps.ToJson(routes));
        Routes = routes;
        SelectedRoute = selected;
        Status = message;
    }

    private void AddRoute(Route route) => Keep([.. Routes, route], route, Loc.Get("GpsAdded", route.Name));

    [RelayCommand]
    private void CaptureRoute() => Guard(() =>
    {
        if (_save is null)
            return;
        var name = string.IsNullOrWhiteSpace(RouteName) ? $"{Loc.Get("GpsRoute")} {Routes.Count + 1}" : RouteName.Trim();
        var route = Gps.Read(_save.Document, name[..Math.Min(name.Length, 80)], GameId);
        if (route.Points.Count + route.Avoid.Count == 0)
        {
            Status = Loc.Get("GpsNoPoints");
            return;
        }
        AddRoute(Gps.Parse(Gps.ToJson(route))); // same checks as an imported one
        RouteName = "";
    });

    [RelayCommand]
    private void ApplyRoute() => Guard(() =>
    {
        if (!CanEdit || SelectedRoute is not { } route)
            return;
        if (route.Game != GameId)
        {
            Status = Loc.Get("GpsWrongGame");
            return;
        }
        Gps.Apply(_save!.Document, route);
        _changes.Add($"GPS: {route.Name}");
        RefreshGps();
        Changed();
        Status = Loc.Get("GpsApplied", route.Name);
    });

    [RelayCommand]
    private void DeleteRoute() => Guard(() =>
    {
        if (SelectedRoute is { } route && Confirm("ConfirmDeleteRoute", route.Name))
            Keep([.. Routes.Where(r => !ReferenceEquals(r, route))], null, Loc.Get("GpsDeleted", route.Name));
    });

    [RelayCommand]
    private void ImportRoute() => Guard(() =>
    {
        var dialog = new OpenFileDialog { Filter = "GPS route (*.json)|*.json" };
        if (dialog.ShowDialog() != true)
            return;
        if (new FileInfo(dialog.FileName).Length > 1024 * 1024)
            throw new InvalidDataException("The route file is too large.");
        AddRoute(Gps.Parse(File.ReadAllText(dialog.FileName)));
    });

    [RelayCommand]
    private void PasteRoute() => Guard(() => AddRoute(Gps.Parse(Clipboard.GetText())));

    [RelayCommand]
    private void ExportRoute() => Guard(() =>
    {
        if (SelectedRoute is not { } route)
            return;
        var name = string.Concat(route.Name.Split(Path.GetInvalidFileNameChars()));
        var dialog = new SaveFileDialog { Filter = "GPS route (*.json)|*.json", FileName = name + ".json" };
        if (dialog.ShowDialog() == true)
            File.WriteAllText(dialog.FileName, Gps.ToJson(route));
    });

    [RelayCommand]
    private void CopyRoute() => Guard(() =>
    {
        if (SelectedRoute is not { } route)
            return;
        Clipboard.SetText(Gps.ToJson(route));
        Status = Loc.Get("GpsCopied");
    });
}
