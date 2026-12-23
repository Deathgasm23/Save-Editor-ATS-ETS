using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

public sealed record Choice(string Id, string Label)
{
    public override string ToString() => Label;
}

// Moving a truck, with its trailer, to the service station of a city.
public sealed partial class MainViewModel
{
    [ObservableProperty] private IReadOnlyList<Choice> _teleportTrucks = [];
    [ObservableProperty] private IReadOnlyList<Choice> _teleportCities = [];
    [ObservableProperty] private Choice? _teleportTruck;
    [ObservableProperty] private Choice? _teleportCity;
    [ObservableProperty] private string _teleportNote = "";

    private void RefreshTeleport()
    {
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
