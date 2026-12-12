using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

public sealed record City(string Id, bool Visited, int Companies, bool HasGarage);

public sealed record Garage(string Id, string City, int Status, int Slots, int Trucks, int Drivers, int Trailers, bool IsHeadquarters)
{
    public bool Owned => Status != World.NotOwned;
    public bool Maxed => Status == World.Large;
}

/// <summary>Cities and garages. Both lists come from the save itself, so map DLCs and mods are included.</summary>
public static class World
{
    public const int NotOwned = 0, Small = 2, Large = 3, Tiny = 6;

    public static int Capacity(int status) => status switch
    {
        NotOwned => 0,
        Tiny => 1,
        Small => 3,
        Large => 5,
        _ => throw new InvalidDataException($"Unknown garage status {status}."),
    };

    public static IReadOnlyList<City> Cities(SiiDocument document)
    {
        // Every company of the map is a unit "company.volatile.<company>.<city>".
        var companies = document.Units.Where(u => u.Type == "company")
            .GroupBy(u => u.Id[(u.Id.LastIndexOf('.') + 1)..])
            .ToDictionary(g => g.Key, g => g.Count());
        var visited = document.Single("economy").ArrayOrEmpty("visited_cities").ToHashSet();
        var garages = document.Units.Where(u => u.Type == "garage").Select(u => u.Id["garage.".Length..]).ToHashSet();

        return
        [
            .. companies.Keys.Union(visited).Order()
                .Select(c => new City(c, visited.Contains(c), companies.GetValueOrDefault(c), garages.Contains(c)))
        ];
    }

    public static BulkResult SetVisited(SiiDocument document, IEnumerable<string> cities, bool visited)
    {
        var economy = document.Single("economy");
        var names = economy.GetArray("visited_cities").ToList();
        var counts = economy.GetArray("visited_cities_count").ToList();
        if (names.Count != counts.Count)
            throw new InvalidDataException("The visited city lists do not match.");

        var result = BulkResult.Apply(cities, city =>
        {
            var i = names.IndexOf(city);
            if (visited == i >= 0)
                return false;
            if (visited)
            {
                names.Add(city);
                counts.Add("1");
            }
            else
            {
                names.RemoveAt(i);
                counts.RemoveAt(i);
            }
            return true;
        });

        if (result.Modified > 0)
        {
            economy.SetArray("visited_cities", names);
            economy.SetArray("visited_cities_count", counts);
        }
        return result;
    }

    public static IReadOnlyList<Garage> Garages(SiiDocument document)
    {
        var headquarters = document.Single("player").Get("hq_city");
        return
        [
            .. document.Units.Where(u => u.Type == "garage").Select(u =>
            {
                var city = u.Id["garage.".Length..];
                var trucks = u.ArrayOrEmpty("vehicles");
                return new Garage(u.Id, city, int.Parse(u.Get("status") ?? "0"), trucks.Count,
                    trucks.Count(v => v != "null"), u.ArrayOrEmpty("drivers").Count(v => v != "null"),
                    u.ArrayOrEmpty("trailers").Count, city == headquarters);
            }).OrderBy(g => g.City)
        ];
    }

    /// <summary>Gives unowned garages the small size. Owned garages keep their size.</summary>
    public static BulkResult Buy(SiiDocument document, IEnumerable<string> ids) =>
        BulkResult.Apply(ids, id => Status(document, id) == NotOwned ? Resize(document, id, Small) : false);

    /// <summary>One step up: tiny to small, small to large. Unowned garages are skipped.</summary>
    public static BulkResult Upgrade(SiiDocument document, IEnumerable<string> ids) =>
        BulkResult.Apply(ids, id => Status(document, id) switch
        {
            NotOwned => null,
            Tiny => Resize(document, id, Small),
            Small => Resize(document, id, Large),
            _ => false,
        });

    public static BulkResult MaxUpgrade(SiiDocument document, IEnumerable<string> ids) =>
        BulkResult.Apply(ids, id => Status(document, id) switch
        {
            NotOwned => null,
            Large => false,
            _ => Resize(document, id, Large),
        });

    public static BulkResult BuyAndMaxUpgrade(SiiDocument document, IEnumerable<string> ids) =>
        BulkResult.Apply(ids, id => Status(document, id) != Large && Resize(document, id, Large));

    /// <summary>Returns false if the garage is not owned or already is the headquarters.</summary>
    public static bool SetHeadquarters(SiiDocument document, string garageId) =>
        Status(document, garageId) != NotOwned
        && document.Single("player").Change("hq_city", garageId["garage.".Length..]);

    private static SiiUnit Unit(SiiDocument document, string id) =>
        document.Find(id) ?? throw new InvalidDataException($"Garage '{id}' is not in the save.");

    private static int Status(SiiDocument document, string id) => int.Parse(Unit(document, id).Get("status")!);

    // Only grows: existing trucks and drivers keep their slots.
    private static bool Resize(SiiDocument document, string id, int status)
    {
        var garage = Unit(document, id);
        foreach (var key in new[] { "vehicles", "drivers" })
        {
            var slots = garage.GetArray(key).ToList();
            while (slots.Count < Capacity(status))
                slots.Add("null");
            garage.SetArray(key, slots);
        }
        garage.Set("status", status.ToString());
        return true;
    }
}
