using CommunityToolkit.Mvvm.ComponentModel;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

/// <summary>One card: a number, its caption, optionally a progress bar and a quick action.</summary>
public sealed record Stat(string Title, string Value, string Note = "", double Ratio = -1, string ActionKey = "")
{
    public bool HasBar => Ratio >= 0;
    public string ActionLabel => ActionKey.Length == 0 ? "" : Loc.Get(ActionKey);
}

/// <summary>Figures shown on the dashboard, the discovery page and above the lists. All come from the loaded data.</summary>
public sealed partial class MainViewModel
{
    [ObservableProperty] private IReadOnlyList<Stat> _overview = [];
    [ObservableProperty] private IReadOnlyList<Stat> _fleetCondition = [];
    [ObservableProperty] private IReadOnlyList<Stat> _discovery = [];
    [ObservableProperty] private IReadOnlyList<Stat> _exploration = [];
    [ObservableProperty] private IReadOnlyList<Detail> _garageSummary = [];
    [ObservableProperty] private VehicleRow? _drivenTruck;
    [ObservableProperty] private string _mapProgress = "—";
    [ObservableProperty] private string _visitedProgress = "—";

    private static Stat Progress(string key, int done, int total, string action = "") => new(
        Loc.Get(key), total == 0 ? "—" : $"{(double)done / total:P2}",
        total == 0 ? Loc.Get("ScanFirst") : Loc.Get("OfTotal", done, total), total == 0 ? 0 : (double)done / total, action);

    private void RefreshStats()
    {
        if (_save is not { } save)
        {
            Overview = Exploration = FleetCondition = Discovery = [];
            GarageSummary = [];
            DrivenTruck = null;
            MapProgress = VisitedProgress = "—";
            return;
        }
        var document = save.Document;
        var player = PlayerData.Read(document);
        var cities = World.Cities(document);
        var garages = World.Garages(document);
        var trucks = Fleet.Trucks(document);
        var trailers = Fleet.Trailers(document);
        var drivers = Drivers.Hired(document);
        var visited = cities.Count(c => c.Visited);
        var owned = garages.Where(g => g.Owned).ToList();
        var maxed = drivers.Count(d => d.Maxed);

        Overview =
        [
            new(Loc.Get("Money"), $"{player.Money:N0}"),
            new(Loc.Get("Experience"), $"{player.Experience:N0}"),
            new(Loc.Get("Trucks"), $"{trucks.Count:N0}"),
            new(Loc.Get("Trailers"), $"{trailers.Count:N0}"),
            new(Loc.Get("Garages"), $"{owned.Count:N0}", Loc.Get("OfTotal", owned.Count, garages.Count)),
            new(Loc.Get("Drivers"), $"{drivers.Count:N0}", Loc.Get("MaxedCount", maxed)),
        ];

        int roads = 0, items = 0;
        if (HasMap)
        {
            var known = GameMap.Unlocked(document, "discovered_items");
            foreach (var id in _map!.Items)
            {
                if (!known.Contains(id))
                    continue;
                items++;
                if (_map.Roads.Contains(id))
                    roads++;
            }
        }
        var dealerCities = HasMap ? _map!.Dealers.Select(d => d.City).Distinct().ToList() : [];
        IReadOnlyList<string> agencyCities = HasMap ? _map!.Agencies : [];
        var dealers = dealerCities.Count(GameMap.Unlocked(document, GameMap.Dealers).Contains);
        var agencies = agencyCities.Count(GameMap.Unlocked(document, GameMap.Agencies).Contains);

        Discovery =
        [
            Progress("Roads", roads, HasMap ? _map!.Roads.Count : 0, "QaRoads"),
            Progress("MapItems", items, HasMap ? _map!.Items.Count : 0, "QaRoads"),
            Progress("Cities", visited, cities.Count, "QaVisit"),
            Progress("Dealers", dealers, dealerCities.Count, "QaDealers"),
            Progress("Agencies", agencies, agencyCities.Count, "QaAgencies"),
        ];
        Exploration = [.. Discovery.Select(s => s with { ActionKey = "" })];

        var broken = trucks.Count(t => t.Damage > 0 || t.UnfixableWear > 0 || t.PermanentKm > 0)
                     + trailers.Count(t => t.Damage > 0 || t.UnfixableWear > 0 || t.PermanentKm > 0);
        FleetCondition =
        [
            new(Loc.Get("TruckCondition"), trucks.Count == 0 ? "—" : $"{1 - trucks.Average(t => t.Damage):P0}"),
            new(Loc.Get("TrailerCondition"), trailers.Count == 0 ? "—" : $"{1 - trailers.Average(t => t.Damage):P0}"),
            new(Loc.Get("AverageFuel"), trucks.Count == 0 ? "—" : $"{trucks.Average(t => t.Fuel):P0}",
                Loc.Get("NeedRefuel", trucks.Count(t => t.Fuel < 0.25f)), ActionKey: "QaRefuel"),
            new(Loc.Get("NeedRepair"), $"{broken:N0}", ActionKey: "QaTrucks"),
        ];

        var freeSlots = owned.Sum(g => g.Slots - g.Trucks);
        var slots = owned.Sum(g => g.Slots);
        GarageSummary =
        [
            new(Loc.Get("OwnedGarages"), $"{owned.Count:N0} / {garages.Count:N0}"),
            new(Loc.Get("GarageSlots"), $"{slots:N0}"),
            new(Loc.Get("OccupiedSlots"), $"{slots - freeSlots:N0}"),
            new(Loc.Get("FreeSlots"), $"{freeSlots:N0}"),
        ];
        DrivenTruck = Pages[TrucksPage].View?.SourceCollection.Cast<Row>().Select(r => r.Data).OfType<VehicleRow>()
            .FirstOrDefault(v => v.Current);
        MapProgress = HasMap ? Discovery[1].Value : "—";
        VisitedProgress = $"{visited:N0} / {cities.Count:N0}";
        Pages[CitiesPage].Stats = []; // shown beside the page title
        Pages[GaragesPage].Stats =
        [
            new(Loc.Get("Owned"), $"{owned.Count:N0}", Loc.Get("OfTotal", owned.Count, garages.Count)),
            new(Loc.Get("FullyUpgraded"), $"{garages.Count(g => g.Maxed):N0}"),
            new(Loc.Get("FreeSlots"), $"{freeSlots:N0}", Loc.Get("OfTotal", freeSlots, owned.Sum(g => g.Slots))),
        ];
        Pages[DriversPage].Stats =
        [
            new(Loc.Get("Drivers"), $"{drivers.Count:N0}", Loc.Get("MaxedCount", maxed)),
            new(Loc.Get("WithoutTruck"), $"{drivers.Count(d => !d.HasTruck):N0}"),
            new(Loc.Get("FreeDriverSlots"), $"{owned.Sum(g => g.Slots - g.Drivers):N0}"),
        ];
        Pages[DealersPage].Stats = HasMap ? [Progress("Discovered", dealers, dealerCities.Count)] : [];
        Pages[AgenciesPage].Stats = HasMap ? [Progress("Discovered", agencies, agencyCities.Count)] : [];
    }
}
