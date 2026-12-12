using System.Text.RegularExpressions;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>Wear values are 0..1. Permanent wear is derived by the game from the "integrity odometer" (km).</summary>
public sealed record Vehicle(
    string Id, string Model, string LicensePlate, string Garage, string Driver, long Odometer,
    float Fuel, float Damage, float UnfixableWear, long PermanentKm, bool IsCurrent);

[Flags]
public enum Repair
{
    Damage = 1,
    UnfixableWear = 2,
    PermanentWear = 4,
    All = Damage | UnfixableWear | PermanentWear,
}

public static class Fleet
{
    private static readonly string[] TruckParts = ["engine", "transmission", "cabin", "chassis"];
    private static readonly string[] TrailerParts = ["trailer_body", "chassis"];

    public static IReadOnlyList<Vehicle> Trucks(SiiDocument document)
    {
        var player = document.Single("player");
        var current = Current(player, "assigned_truck", "my_truck");
        return [.. player.ArrayOrEmpty("trucks").Select(id => Describe(document, Unit(document, id), TruckParts, current))];
    }

    public static IReadOnlyList<Vehicle> Trailers(SiiDocument document)
    {
        var player = document.Single("player");
        var current = Current(player, "assigned_trailer", "my_trailer");
        return
        [
            .. player.ArrayOrEmpty("trailers").Select(id =>
            {
                // A double or road train is one owned trailer with more trailers chained behind it.
                var chain = Chain(document, id).Select(u => Describe(document, u, TrailerParts, current)).ToList();
                return chain[0] with
                {
                    Damage = chain.Max(t => t.Damage),
                    UnfixableWear = chain.Max(t => t.UnfixableWear),
                    PermanentKm = chain.Max(t => t.PermanentKm),
                };
            })
        ];
    }

    public static BulkResult RepairTrucks(SiiDocument document, IEnumerable<string> ids, Repair what) =>
        BulkResult.Apply(ids, id => RepairUnit(Unit(document, id), TruckParts, what));

    public static BulkResult RepairTrailers(SiiDocument document, IEnumerable<string> ids, Repair what) =>
        BulkResult.Apply(ids, id => Chain(document, id)
            .Aggregate(false, (changed, trailer) => RepairUnit(trailer, TrailerParts, what) | changed));

    public static BulkResult Refuel(SiiDocument document, IEnumerable<string> ids, int percent)
    {
        if (percent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(percent), percent, "0 .. 100");
        var value = SiiValue.Format(percent / 100f);
        return BulkResult.Apply(ids, id =>
        {
            var truck = Unit(document, id);
            return truck.Get("fuel_relative") is null ? null : truck.Change("fuel_relative", value);
        });
    }

    private static bool RepairUnit(SiiUnit unit, string[] parts, Repair what)
    {
        var changed = false;
        foreach (var part in parts.Append("wheels"))
        {
            if (what.HasFlag(Repair.Damage))
                changed |= Zero(unit, $"{part}_wear");
            if (what.HasFlag(Repair.UnfixableWear))
                changed |= Zero(unit, $"{part}_wear_unfixable");
        }
        if (what.HasFlag(Repair.PermanentWear))
            changed |= unit.Change("integrity_odometer", "0") | unit.Change("integrity_odometer_float_part", "0");
        return changed;
    }

    // Wheels are an array, the other parts a single value.
    private static bool Zero(SiiUnit unit, string key)
    {
        if (!key.StartsWith("wheels", StringComparison.Ordinal))
            return unit.Change(key, "0");
        var values = unit.ArrayOrEmpty(key);
        if (values.All(v => v == "0"))
            return false;
        unit.SetArray(key, [.. values.Select(_ => "0")]);
        return true;
    }

    private static float Worst(SiiUnit unit, string key) =>
        key.StartsWith("wheels", StringComparison.Ordinal)
            ? unit.ArrayOrEmpty(key).Select(SiiValue.Float).DefaultIfEmpty().Max()
            : SiiValue.Float(unit.Get(key));

    private static Vehicle Describe(SiiDocument document, SiiUnit unit, string[] parts, string? current)
    {
        var garage = "";
        var driver = "";
        foreach (var g in document.Units.Where(u => u.Type == "garage"))
        {
            var key = parts == TruckParts ? "vehicles" : "trailers";
            var slot = g.ArrayOrEmpty(key).ToList().IndexOf(unit.Id);
            if (slot < 0)
                continue;
            garage = g.Id["garage.".Length..];
            var drivers = g.ArrayOrEmpty("drivers");
            if (key == "vehicles" && slot < drivers.Count && drivers[slot] != "null")
                driver = drivers[slot];
            break;
        }

        var all = parts.Append("wheels").ToArray();
        return new Vehicle(unit.Id, Model(document, unit), Plate(unit.Get("license_plate")), garage, driver,
            long.Parse(unit.Get("odometer") ?? "0"), SiiValue.Float(unit.Get("fuel_relative")),
            all.Max(p => Worst(unit, $"{p}_wear")), all.Max(p => Worst(unit, $"{p}_wear_unfixable")),
            long.Parse(unit.Get("integrity_odometer") ?? "0"), unit.Id == current);
    }

    // The accessory whose data_path ends in "/data.sii" names the vehicle: /def/vehicle/truck/<brand.model>/data.sii
    private static string Model(SiiDocument document, SiiUnit vehicle)
    {
        foreach (var id in vehicle.ArrayOrEmpty("accessories"))
        {
            var path = document.Find(id)?.Get("data_path")?.Trim('"');
            if (path is not null && path.EndsWith("/data.sii", StringComparison.Ordinal))
                return path.Split('/')[^2];
        }
        return "";
    }

    private static string Plate(string? value) =>
        value is null ? "" : Regex.Replace(Profiles.Unescape(value).Split('|')[0], "<[^>]*>", "").Trim('"').Trim();

    private static string? Current(SiiUnit player, string assigned, string own) =>
        player.Get(assigned) is { } a && a != "null" ? a : player.Get(own);

    private static IEnumerable<SiiUnit> Chain(SiiDocument document, string id)
    {
        var seen = new HashSet<string>();
        for (string? next = id; next is not (null or "null") && seen.Add(next);)
        {
            var unit = Unit(document, next);
            yield return unit;
            next = unit.Get("slave_trailer");
        }
    }

    private static SiiUnit Unit(SiiDocument document, string id) =>
        document.Find(id) ?? throw new InvalidDataException($"Vehicle '{id}' is not in the save.");
}
