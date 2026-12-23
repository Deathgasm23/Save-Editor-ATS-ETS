using System.IO;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

public sealed record Choice(string Id, string Label)
{
    public override string ToString() => Label;
}

/// <summary>A city on the teleport map, in canvas pixels.</summary>
public sealed record MapPoint(string Id, string Name, double X, double Y);

public sealed record MapLabel(string Name, double X, double Y);

// Moving a truck, with its trailer, to the service station of a city.
public sealed partial class MainViewModel
{
    [ObservableProperty] private IReadOnlyList<Choice> _teleportTrucks = [];
    [ObservableProperty] private IReadOnlyList<Choice> _teleportCities = [];
    [ObservableProperty] private Choice? _teleportTruck;
    [ObservableProperty] private Choice? _teleportCity;
    [ObservableProperty] private string _teleportNote = "";

    private const double MapSize = 640, MapMargin = 12;

    [ObservableProperty] private IReadOnlyList<MapPoint> _mapPoints = [];
    [ObservableProperty] private double _mapHeight = 400;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(MapDetail))]
    private double _mapZoom = 1;

    /// <summary>Set when a zoom ends: redrawing 100,000 road pieces on every frame would stutter.</summary>
    [ObservableProperty] private double _mapLine = 0.8;

    // Dots, names and lines grow slower than the map, so zooming in opens up room between them.
    public double MapDetail => 1 / Math.Sqrt(MapZoom);
    [ObservableProperty] private MapPoint? _mapSelected;

    partial void OnTeleportCityChanged(Choice? value) => MapSelected = MapPoints.FirstOrDefault(p => p.Id == value?.Id);

    [ObservableProperty] private Geometry _mapRoads = Geometry.Empty;
    [ObservableProperty] private IReadOnlyList<MapLabel> _mapCountries = [];
    private MapData? _drawn;

    private void RefreshMap()
    {
        if (!HasMap || _map!.Points.Count < 2)
        {
            (MapPoints, MapCountries, MapRoads, _drawn) = ([], [], Geometry.Empty, null);
            return;
        }
        if (ReferenceEquals(_drawn, _map))
            return; // the drawing only changes with the scan
        _drawn = _map;
        var xs = _map.Points.Values.Select(p => p.X).Concat(_map.Lines.SelectMany(l => new[] { l.X1, l.X2 }));
        var zs = _map.Points.Values.Select(p => p.Z).Concat(_map.Lines.SelectMany(l => new[] { l.Z1, l.Z2 }));
        var (west, north, east, south) = (xs.Min(), zs.Min(), xs.Max(), zs.Max());
        var scale = (MapSize - 2 * MapMargin) / Math.Max(1, Math.Max(east - west, south - north));
        MapHeight = (south - north) * scale + 2 * MapMargin;
        Point At(float x, float z) => new((x - west) * scale + MapMargin, (z - north) * scale + MapMargin);

        var roads = new StreamGeometry();
        using (var pen = roads.Open())
            foreach (var l in _map.Lines)
            {
                pen.BeginFigure(At(l.X1, l.Z1), false, false);
                pen.LineTo(At(l.X2, l.Z2), true, false);
            }
        roads.Freeze();
        MapRoads = roads;
        MapPoints =
        [
            .. _map.Points.Select(p => (p.Key, At: At(p.Value.X, p.Value.Z)))
                .Select(p => new MapPoint(p.Key, CityName(p.Key), p.At.X - 4, p.At.Y - 4)),
        ];
        // A country's name sits in the middle of its cities.
        MapCountries =
        [
            .. MapPoints.GroupBy(p => Country(p.Id)).Where(g => g.Key.Length > 0)
                .Select(g => new MapLabel(g.Key.ToUpperInvariant(), Math.Max(4, g.Average(p => p.X) - g.Key.Length * 3.5), g.Average(p => p.Y) - 6)),
        ];
    }

    /// <summary>A click on the map chooses the city and, after a question, moves the truck there.</summary>
    [RelayCommand]
    private void PickOnMap(string id)
    {
        TeleportCity = TeleportCities.FirstOrDefault(c => c.Id == id);
        if (CanEdit && TeleportTruck is { } truck && TeleportCity is { } city
            && Confirm("TeleportConfirm", truck.Label.Split("  (")[0], city.Label))
            TeleportNow();
    }

    private void RefreshTeleport()
    {
        RefreshMap();
        TeleportCities = !HasMap ? [] :
        [
            .. _map!.Stations.Keys
                .Select(id => new Choice(id, _map.Cities.TryGetValue(id, out var city) ? city.Name : id))
                .OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase),
        ];
        TeleportCity = TeleportCities.FirstOrDefault(c => c.Id == TeleportCity?.Id);

        var chosen = TeleportTruck?.Id;
        TeleportTrucks = [];
        TeleportNote = "";
        if (_save is null)
            return;
        try
        {
            var current = Driven.Vehicles(_save.Document).Truck;
            TeleportTrucks =
            [
                .. Fleet.Trucks(_save.Document).Select(v =>
                {
                    var parts = v.Model.Split('.', 2); // "brand.model"
                    var name = $"{Brand(parts[0])} {(parts.Length > 1 ? parts[1] : "")} {v.LicensePlate}".Trim();
                    return new Choice(v.Id, v.Id == current ? $"{name}  ({Loc.Get("TeleportDriven")})" : name);
                }),
            ];
            TeleportTruck = TeleportTrucks.FirstOrDefault(c => c.Id == (chosen ?? current));
            if (IsScanning && !HasMap)
                TeleportNote = Loc.Get("ScanBackground");
            else if (current is null)
                TeleportNote = Loc.Get("TeleportNoTruck");
            else if (!HasMap)
                TeleportNote = Loc.Get("TeleportNeedsMap");
        }
        catch (Exception e) when (e is InvalidOperationException or InvalidDataException or KeyNotFoundException or FormatException)
        {
            TeleportNote = Loc.Get("Error", e.Message);
        }
    }

    [RelayCommand]
    private void TeleportNow() => Guard(() =>
    {
        if (!CanEdit)
            return;
        if (TeleportTruck is not { } truck || TeleportCity is not { } city || !HasMap)
        {
            Status = Loc.Get("TeleportChoose");
            return;
        }
        try
        {
            Core.Teleport.To(_save!.Document, truck.Id, new TruckPosition(Positions.Format, 1, city.Id, GameId, _map!.Stations[city.Id]));
        }
        catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or FormatException)
        {
            Status = Loc.Get("Error", e.Message);
            return;
        }
        _changes.Add(Loc.Get("TeleportDone", truck.Label.Split("  (")[0], city.Label));
        FillPages();
        Changed();
        Status = Loc.Get("TeleportDone", truck.Label.Split("  (")[0], city.Label);
    });
}
