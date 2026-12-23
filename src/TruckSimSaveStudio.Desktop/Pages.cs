using System.Globalization;
using System.Numerics;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Desktop;

// Flat display rows; property names are the DataGrid column paths.
public sealed record CityRow(
    string Name, string Country, bool Visited, string Garage, string Dealer, string Agency, int Companies, string Id);

public sealed record GarageRow(
    string City, bool Owned, int Status, int Slots, int Trucks, int Drivers, int Trailers, bool Headquarters, bool Maxed);

public sealed record VehicleRow(
    string Manufacturer, string Model, string Plate, string Garage, string Driver, long Odometer,
    double Fuel, double Damage, double Wear, long PermanentKm, bool Current);

public sealed record DriverRow(
    string Driver, string Garage, string City, int Adr, int LongDistance, int HighValue, int Fragile, int Urgent, int Eco,
    long Experience, bool Truck, bool Maxed, System.Windows.Media.ImageSource? Icon);

public sealed record DealerRow(string City, string Country, string Brand, bool Discovered);

public sealed record AgencyRow(string City, string Country, bool Discovered);

public sealed partial class MainViewModel
{
    private const int CitiesPage = 0, GaragesPage = 1, TrucksPage = 2, TrailersPage = 3, DriversPage = 4, DealersPage = 5, AgenciesPage = 6, RecruitsPage = 7;

    private static readonly string[] SkillChoices = ["AllSkills", "Adr", "LongDistance", "HighValue", "Fragile", "Urgent", "Eco"];

    private Dictionary<string, string> _driverTargets = []; // garage as shown -> unit id

    private ListPage[] CreatePages()
    {
        var cities = new ListPage(Loc.Get("Cities"),
            [new(Loc.Get("City"), "Name"), new(Loc.Get("Country"), "Country"), new(Loc.Get("Visited"), "Visited"),
             new(Loc.Get("CityGarage"), "Garage"), new(Loc.Get("Dealer"), "Dealer"), new(Loc.Get("Agency"), "Agency"),
             new(Loc.Get("Companies"), "Companies")],
            []);
        cities.AddFacet(new Facet(Loc.Get("Country")));
        cities.AddFacet(new Facet(Loc.Get("Visited"),
            new(Loc.Get("Yes"), r => ((CityRow)r).Visited), new(Loc.Get("No"), r => !((CityRow)r).Visited)));
        cities.AddFacet(new Facet(Loc.Get("CityGarage"),
            new(Loc.Get("Owned"), r => ((CityRow)r).Garage.StartsWith('✓')),
            new(Loc.Get("Unowned"), r => ((CityRow)r).Garage.StartsWith('✗'))));
        Add(cities, "Visit", (d, ids) => World.SetVisited(d, ids, true));
        Add(cities, "Unvisit", (d, ids) => World.SetVisited(d, ids, false));
        Add(cities, "BuyCityGarages", (d, ids) =>
            World.Buy(d, ids.Select(city => "garage." + city).Where(id => d.Find(id) is not null)));

        var garages = new ListPage(Loc.Get("Garages"),
            [new(Loc.Get("City"), "City"), new(Loc.Get("Owned"), "Owned"), new(Loc.Get("Capacity"), "Slots"),
             new(Loc.Get("Trucks"), "Trucks"), new(Loc.Get("Drivers"), "Drivers"), new(Loc.Get("Trailers"), "Trailers"),
             new(Loc.Get("Headquarters"), "Headquarters")],
            [new(Loc.Get("Owned"), r => ((GarageRow)r).Owned), new(Loc.Get("Unowned"), r => !((GarageRow)r).Owned),
             new(Loc.Get("NotMaxed"), r => !((GarageRow)r).Maxed)])
        { CardOf = r => GarageCard((GarageRow)r) };
        Add(garages, "Buy", World.Buy);
        Add(garages, "Upgrade", World.Upgrade);
        Add(garages, "MaxUpgrade", World.MaxUpgrade);
        Add(garages, "BuyAndMax", World.BuyAndMaxUpgrade);
        Add(garages, "SetHeadquarters", (d, ids) => ids.Count == 1
            ? BulkResult.Apply(ids, id => World.SetHeadquarters(d, id) ? true : null)
            : throw new InvalidOperationException(Loc.Get("OneGarage")));

        Column[] vehicleColumns =
        [
            new(Loc.Get("Manufacturer"), "Manufacturer"), new(Loc.Get("Model"), "Model"), new(Loc.Get("Plate"), "Plate"),
            new(Loc.Get("Garage"), "Garage"),
        ];
        Column[] wearColumns =
        [
            new(Loc.Get("Damage"), "Damage", "{0:P0}"), new(Loc.Get("Wear"), "Wear", "{0:P0}"),
            new(Loc.Get("PermanentKm"), "PermanentKm", "{0:N0}"), new(Loc.Get("Current"), "Current"),
        ];

        var trucks = new ListPage(Loc.Get("Trucks"),
            [.. vehicleColumns, new(Loc.Get("Driver"), "Driver"), new(Loc.Get("Mileage"), "Odometer", "{0:N0}"),
             new(Loc.Get("Fuel"), "Fuel", "{0:P0}"), .. wearColumns],
            [new(Loc.Get("Damaged"), r => IsDamaged((VehicleRow)r)), new(Loc.Get("LowFuel"), r => ((VehicleRow)r).Fuel < 0.25),
             new(Loc.Get("Current"), r => ((VehicleRow)r).Current)])
        { CardOf = r => VehicleCard((VehicleRow)r, fuel: true) };
        Add(trucks, "Repair", (d, ids) => Fleet.RepairTrucks(d, ids, Repair.Damage));
        Add(trucks, "RemoveWear", (d, ids) => Fleet.RepairTrucks(d, ids, Repair.UnfixableWear));
        Add(trucks, "RemovePermanent", (d, ids) => Fleet.RepairTrucks(d, ids, Repair.PermanentWear));
        Add(trucks, "Refill", (d, ids) => Fleet.Refuel(d, ids, 100));
        Add(trucks, "FullRestore", RestoreTrucks);

        var trailers = new ListPage(Loc.Get("Trailers"), [.. vehicleColumns, .. wearColumns],
            [new(Loc.Get("Damaged"), r => IsDamaged((VehicleRow)r)), new(Loc.Get("Current"), r => ((VehicleRow)r).Current)])
        { CardOf = r => VehicleCard((VehicleRow)r, fuel: false) };
        Add(trailers, "Repair", (d, ids) => Fleet.RepairTrailers(d, ids, Repair.Damage));
        Add(trailers, "RemoveWear", (d, ids) => Fleet.RepairTrailers(d, ids, Repair.UnfixableWear));
        Add(trailers, "RemovePermanent", (d, ids) => Fleet.RepairTrailers(d, ids, Repair.PermanentWear));
        Add(trailers, "FullRestore", (d, ids) => Fleet.RepairTrailers(d, ids, Repair.All));

        return [cities, garages, trucks, trailers, CreateDrivers(), CreateDealers(), CreateAgencies(), CreateRecruits()];
    }

    private ListPage CreateDrivers()
    {
        var page = new ListPage(Loc.Get("Drivers"),
            [new(Loc.Get("Driver"), "Driver"), new(Loc.Get("Garage"), "Garage"), new(Loc.Get("CurrentCity"), "City"),
             new("ADR", "Adr"), new(Loc.Get("LongDistance"), "LongDistance"), new(Loc.Get("HighValue"), "HighValue"),
             new(Loc.Get("Fragile"), "Fragile"), new(Loc.Get("Urgent"), "Urgent"), new(Loc.Get("Eco"), "Eco"),
             new("XP", "Experience", "{0:N0}"), new(Loc.Get("HasTruck"), "Truck")],
            [new(Loc.Get("NotMaxed"), r => !((DriverRow)r).Maxed), new(Loc.Get("WithoutTruck"), r => !((DriverRow)r).Truck),
             new(Loc.Get("WithoutGarage"), r => ((DriverRow)r).Garage.Length == 0)])
        { CardOf = r => DriverCard((DriverRow)r), HasIcons = true };
        var skills = SkillChoices.Select(k => Loc.Get(k)).ToArray();
        var skill = new Field(Loc.Get("Skill"), skills[0]) { IsChoice = true, Options = skills };
        var level = new Field(Loc.Get("LevelRange"), "6");
        var xp = new Field("XP", "100000");
        var garage = new Field(Loc.Get("ToGarage")) { IsChoice = true };
        page.Fields.AddRange([skill, level, xp, garage]);

        Add(page, "MaxSkills", (d, ids) => Drivers.SetSkills(d, ids, DriverSkills.Max));
        Add(page, "ResetSkills", (d, ids) => Drivers.SetSkills(d, ids, DriverSkills.None));
        Add(page, "SetSkill", (d, ids) =>
            SetSkill(d, ids, Array.IndexOf(skills, skill.Value), Number(level.Value, PlayerData.MaxSkill)));
        Add(page, "SetExperience", (d, ids) =>
            Drivers.SetExperience(d, ids, (uint)Number(xp.Value, (int)PlayerData.MaxExperience)));
        Add(page, "MoveDriver", (d, ids) =>
        {
            var target = _driverTargets.GetValueOrDefault(garage.Value)
                ?? throw new InvalidOperationException(Loc.Get("ChooseGarage"));
            return BulkResult.Apply(ids, id => Drivers.Move(d, id, target));
        });
        Add(page, "Fire", (d, ids) => BulkResult.Apply(ids, id => Drivers.Fire(d, id) ? true : null));
        return page;
    }

    /// <summary>Which is an index into SkillChoices; 0 is every skill. ADR level n unlocks the first n classes.</summary>
    private static BulkResult SetSkill(SiiDocument document, IReadOnlyList<string> ids, int which, int level)
    {
        var current = Drivers.Hired(document).ToDictionary(d => d.Id, d => d.Skills);
        var adr = (1 << level) - 1;
        return BulkResult.Apply(ids, id =>
        {
            var s = current[id];
            var wanted = which switch
            {
                1 => s with { Adr = adr },
                2 => s with { LongDistance = level },
                3 => s with { HighValue = level },
                4 => s with { Fragile = level },
                5 => s with { Urgent = level },
                6 => s with { Eco = level },
                _ => new DriverSkills(adr, level, level, level, level, level),
            };
            return Drivers.SetSkills(document, [id], wanted).Modified > 0;
        });
    }

    private static int Number(string text, int max) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value <= max
            ? value
            : throw new FormatException($"0 .. {max:N0}");

    private ListPage CreateRecruits()
    {
        var page = new ListPage(Loc.Get("Recruits"),
            [new(Loc.Get("Driver"), "Driver"), new("ADR", "Adr"), new(Loc.Get("LongDistance"), "LongDistance"),
             new(Loc.Get("HighValue"), "HighValue"), new(Loc.Get("Fragile"), "Fragile"), new(Loc.Get("Urgent"), "Urgent"),
             new(Loc.Get("Eco"), "Eco"), new("XP", "Experience", "{0:N0}")],
            []) { HasIcons = true };
        var garage = new Field(Loc.Get("ToGarage")) { IsChoice = true };
        page.Fields.Add(garage);
        Add(page, "Hire", (d, ids) =>
        {
            var target = _driverTargets.GetValueOrDefault(garage.Value)
                ?? throw new InvalidOperationException(Loc.Get("ChooseGarage"));
            return BulkResult.Apply(ids, id => Drivers.Hire(d, id, target));
        });
        return page;
    }

    private ListPage CreateDealers()
    {
        var page = new ListPage(Loc.Get("Dealers"),
            [new(Loc.Get("City"), "City"), new(Loc.Get("Country"), "Country"), new(Loc.Get("Manufacturer"), "Brand"),
             new(Loc.Get("Discovered"), "Discovered")],
            [new(Loc.Get("Discovered"), r => ((DealerRow)r).Discovered), new(Loc.Get("Undiscovered"), r => !((DealerRow)r).Discovered)]);
        Add(page, "Discover", (d, ids) => GameMap.SetUnlocked(d, GameMap.Dealers, ids, true));
        Add(page, "Undiscover", (d, ids) => GameMap.SetUnlocked(d, GameMap.Dealers, ids, false));
        return page;
    }

    private ListPage CreateAgencies()
    {
        var page = new ListPage(Loc.Get("Agencies"),
            [new(Loc.Get("City"), "City"), new(Loc.Get("Country"), "Country"), new(Loc.Get("Discovered"), "Discovered")],
            [new(Loc.Get("Discovered"), r => ((AgencyRow)r).Discovered), new(Loc.Get("Undiscovered"), r => !((AgencyRow)r).Discovered)]);
        Add(page, "Discover", (d, ids) => GameMap.SetUnlocked(d, GameMap.Agencies, ids, true));
        Add(page, "Undiscover", (d, ids) => GameMap.SetUnlocked(d, GameMap.Agencies, ids, false));
        return page;
    }

    private void FillPages()
    {
        if (_save is not { } save)
        {
            foreach (var page in Pages)
            {
                page.EmptyText = Loc.Get("ChooseSave");
                page.Stats = [];
                page.Show([]);
            }
            RefreshStats();
            RefreshGps();
            RefreshPosition();
            RefreshTeleport();
            RefreshJobs();
            return;
        }
        var document = save.Document;
        foreach (var page in Pages)
            page.EmptyText = Loc.Get("NoItems");

        FillCities(document);
        Pages[GaragesPage].Show(World.Garages(document).Select(g =>
            (g.Id, (object)new GarageRow(CityName(g.City), g.Owned, g.Status, g.Slots, g.Trucks, g.Drivers, g.Trailers,
                g.IsHeadquarters, g.Maxed))));
        Pages[TrucksPage].Show(Fleet.Trucks(document).Select(VehicleItem));
        Pages[TrailersPage].Show(Fleet.Trailers(document).Select(VehicleItem));
        FillDrivers(document);
        FillDealers(document);
        RefreshStats();
        RefreshGps();
        RefreshPosition();
        RefreshTeleport();
        RefreshJobs();
    }

    private void FillCities(SiiDocument document)
    {
        var page = Pages[CitiesPage];
        var garages = World.Garages(document).ToDictionary(g => g.City);
        var dealerCities = HasMap ? _map!.Dealers.Select(d => d.City).ToHashSet() : [];
        var agencyCities = HasMap ? _map!.Agencies.ToHashSet() : [];
        var dealers = GameMap.Unlocked(document, GameMap.Dealers);
        var agencies = GameMap.Unlocked(document, GameMap.Agencies);
        // A dash: the city has none, or the map has not been read yet.
        string Place(bool exists, bool found) => !exists ? "—" : found ? "✓ " + Loc.Get("Discovered") : "✗ " + Loc.Get("Undiscovered");
        var rows = World.Cities(document).Select(c => new CityRow(
            CityName(c.Id), Country(c.Id), c.Visited,
            !garages.TryGetValue(c.Id, out var g) ? "—"
                : g.Owned ? $"✓ {Loc.Get("Owned")} ({g.Trucks}/{g.Slots})" : "✗ " + Loc.Get("Unowned"),
            Place(dealerCities.Contains(c.Id), dealers.Contains(c.Id)),
            Place(agencyCities.Contains(c.Id), agencies.Contains(c.Id)), c.Companies, c.Id)).ToList();
        page.Facets[0].SetOptions(rows.Select(r => r.Country).Where(n => n.Length > 0).Distinct().Order()
            .Select(name => new Filter(name, r => ((CityRow)r).Country == name)));
        page.Show(rows.Select(r => (r.Id, (object)r)));
    }

    private void FillDrivers(SiiDocument document)
    {
        var page = Pages[DriversPage];
        var drivers = Drivers.Hired(document);
        page.Show(drivers.Select(d => (d.Id, (object)new DriverRow(
            "#" + d.Id[(d.Id.LastIndexOf('.') + 1)..], d.Garage.Length == 0 ? "" : CityName(d.Garage), CityName(d.CurrentCity),
            BitOperations.PopCount((uint)d.Skills.Adr), d.Skills.LongDistance, d.Skills.HighValue, d.Skills.Fragile,
            d.Skills.Urgent, d.Skills.Eco, d.Experience, d.HasTruck, d.Maxed, Icon(d.Id)))));
        page.SetExtraFilters(drivers.Where(d => d.Garage.Length > 0).Select(d => CityName(d.Garage)).Distinct().Order()
            .Select(name => new Filter($"{Loc.Get("Garage")}: {name}", r => ((DriverRow)r).Garage == name)));

        _driverTargets = World.Garages(document).Where(g => g.Owned && g.Slots > g.Drivers)
            .ToDictionary(g => $"{CityName(g.City)} ({g.Slots - g.Drivers})", g => g.Id);
        var target = page.Fields[^1];
        var chosen = target.Value;
        target.Options = [.. _driverTargets.Keys.Order()];
        target.Value = target.Options.Contains(chosen) ? chosen : "";

        var recruits = Pages[RecruitsPage];
        recruits.Show(Drivers.Available(document).Select(d => (d.Id, (object)new DriverRow(
            "#" + d.Id[(d.Id.LastIndexOf('.') + 1)..], "", "", BitOperations.PopCount((uint)d.Skills.Adr),
            d.Skills.LongDistance, d.Skills.HighValue, d.Skills.Fragile, d.Skills.Urgent, d.Skills.Eco, d.Experience,
            false, d.Maxed, Icon(d.Id)))));
        var into = recruits.Fields[0];
        var picked = into.Value;
        into.Options = target.Options;
        into.Value = into.Options.Contains(picked) ? picked : "";
    }

    private void FillDealers(SiiDocument document)
    {
        var dealers = Pages[DealersPage];
        var agencies = Pages[AgenciesPage];
        if (!HasMap)
        {
            dealers.Show([]);
            agencies.Show([]);
            dealers.EmptyText = agencies.EmptyText = Loc.Get("ScanFirst");
            return;
        }
        var found = GameMap.Unlocked(document, GameMap.Dealers);
        dealers.Show(_map!.Dealers.DistinctBy(d => d.City).Select(d => (d.City, (object)new DealerRow(
            CityName(d.City), Country(d.City), Brand(d.Brand), found.Contains(d.City)))));
        dealers.SetExtraFilters(_map.Dealers.Select(d => Brand(d.Brand)).Where(b => b.Length > 0).Distinct().Order()
            .Select(brand => new Filter(brand, r => ((DealerRow)r).Brand == brand)));

        var hired = GameMap.Unlocked(document, GameMap.Agencies);
        agencies.Show(_map.Agencies.Select(city => (city, (object)new AgencyRow(CityName(city), Country(city), hired.Contains(city)))));
    }

    // The game stores native names; those in another alphabet are shown by their Latin id instead.
    private string CityName(string id) =>
        _map?.Cities.TryGetValue(id, out var city) == true && city.Name.All(c => c < 0x250) ? city.Name : Title(id);

    private string Country(string id) => _map?.Cities.TryGetValue(id, out var city) != true ? ""
        : city!.Country == "uk" ? "UK" : Title(city.Country);

    private static string Brand(string token) => token switch
    {
        "man" => "MAN",
        "daf" => "DAF",
        "mb" => "Mercedes-Benz",
        _ => Title(token),
    };

    private (string, object) VehicleItem(Vehicle v)
    {
        // Accessory folders are "brand.model".
        var parts = v.Model.Split('.', 2);
        return (v.Id, new VehicleRow(Brand(parts[0]), parts.Length > 1 ? parts[1] : "", v.LicensePlate, CityName(v.Garage),
            v.Driver.StartsWith("driver.", StringComparison.Ordinal) ? "#" + v.Driver[(v.Driver.LastIndexOf('.') + 1)..] : v.Driver, v.Odometer, v.Fuel, v.Damage, v.UnfixableWear, v.PermanentKm, v.IsCurrent));
    }

    private static string Title(string id) => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(id.Replace('_', ' '));

    private static bool IsDamaged(VehicleRow v) => v.Damage > 0 || v.Wear > 0 || v.PermanentKm > 0;

    private void Add(ListPage page, string key, Func<SiiDocument, IReadOnlyList<string>, BulkResult> operation)
    {
        var label = Loc.Get(key);
        page.Actions.Add(new PageAction(label, new RelayCommand<string?>(id => Apply(page, label, operation, id), _ => CanEdit)));
    }

    private void Apply(ListPage page, string label, Func<SiiDocument, IReadOnlyList<string>, BulkResult> operation, string? one)
    {
        IReadOnlyList<string> ids = one is null ? page.CheckedIds : [one];
        if (ids.Count == 0)
        {
            Status = Loc.Get("NothingSelected");
            return;
        }
        ApplyOperation(label, d => operation(d, ids), page.Title);
    }

    // Changes the loaded copy only; nothing reaches the disk before Save.
    private void ApplyOperation(string label, Func<SiiDocument, BulkResult> operation, string? scope = null)
    {
        try
        {
            var result = operation(_save!.Document);
            if (result.Modified > 0)
                _changes.Add($"{(scope is null ? "" : $"{scope} — ")}{label}: {result.Modified}");
            Status = Loc.Get("Result", label, result.Selected, result.Modified, result.AlreadyDone, result.Skipped);
        }
        catch (Exception e) when (e is FormatException or InvalidOperationException)
        {
            Status = Loc.Get("Error", e.Message); // a bad input is refused before anything changes
        }
        catch (Exception e)
        {
            _changes.Add(Loc.Get("Error", label)); // the copy may be half changed, so it stays "unsaved" until discarded
            Status = Loc.Get("Error", e.Message);
        }
        FillPages();
        Changed();
    }
}
