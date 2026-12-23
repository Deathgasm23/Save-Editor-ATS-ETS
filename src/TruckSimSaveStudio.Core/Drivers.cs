using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>Skill levels as the save stores them. ADR is one bit per class.</summary>
public sealed record DriverSkills(int Adr, int LongDistance, int HighValue, int Fragile, int Urgent, int Eco)
{
    public static readonly DriverSkills Max = new(PlayerData.MaxAdr, PlayerData.MaxSkill, PlayerData.MaxSkill,
        PlayerData.MaxSkill, PlayerData.MaxSkill, PlayerData.MaxSkill);

    public static readonly DriverSkills None = new(0, 0, 0, 0, 0, 0);
}

public sealed record Driver(
    string Id, DriverSkills Skills, uint Experience, string Garage, int Slot, string CurrentCity, bool HasTruck)
{
    public bool Maxed => Skills == DriverSkills.Max;
}

/// <summary>The hired AI drivers. The player is listed in the same array but has no skills here.</summary>
public static class Drivers
{
    private static readonly string[] SkillFields = ["adr", "long_dist", "heavy", "fragile", "urgent", "mechanical"];

    public static IReadOnlyList<Driver> Hired(SiiDocument document)
    {
        var garages = document.Units.Where(u => u.Type == "garage").ToList();
        return
        [
            .. document.Single("player").ArrayOrEmpty("drivers")
                .Select(document.Find)
                .Where(u => u?.Type == "driver_ai")
                .Select(u => Describe(u!, garages))
        ];
    }

    public static BulkResult SetSkills(SiiDocument document, IEnumerable<string> ids, DriverSkills skills)
    {
        int[] values = [skills.Adr, skills.LongDistance, skills.HighValue, skills.Fragile, skills.Urgent, skills.Eco];
        if (values[0] is < 0 or > PlayerData.MaxAdr || values.Skip(1).Any(v => v is < 0 or > PlayerData.MaxSkill))
            throw new ArgumentOutOfRangeException(nameof(skills));
        return BulkResult.Apply(ids, id =>
        {
            var driver = Unit(document, id);
            var changed = false;
            for (var i = 0; i < SkillFields.Length; i++)
                changed |= driver.Change(SkillFields[i], values[i].ToString());
            return changed;
        });
    }

    public static BulkResult SetExperience(SiiDocument document, IEnumerable<string> ids, uint experience)
    {
        if (experience > PlayerData.MaxExperience)
            throw new ArgumentOutOfRangeException(nameof(experience));
        return BulkResult.Apply(ids, id => Unit(document, id).Change("experience_points", experience.ToString()));
    }

    /// <summary>
    /// Moves a driver to a free slot of an owned garage. Trucks stay where they are: a slot's truck belongs to the slot.
    /// Returns false if already there and null if the garage is not owned or full.
    /// </summary>
    public static bool? Move(SiiDocument document, string driverId, string garageId)
    {
        var driver = Unit(document, driverId);
        var target = document.Find(garageId) is { Type: "garage" } g
            ? g
            : throw new InvalidDataException($"Garage '{garageId}' is not in the save.");
        var to = target.GetArray("drivers").ToList();
        if (to.Contains(driverId))
            return false;
        var free = to.IndexOf("null");
        if (free < 0)
            return null;

        foreach (var garage in document.Units.Where(u => u.Type == "garage"))
        {
            var from = garage.ArrayOrEmpty("drivers").ToList();
            var at = from.IndexOf(driverId);
            if (at < 0)
                continue;
            from[at] = "null";
            garage.SetArray("drivers", from);
        }
        to[free] = driverId;
        target.SetArray("drivers", to);
        driver.Change("hometown", garageId["garage.".Length..]);
        return true;
    }

    private static readonly string[] PlayerArrays = ["driver_flags", "driver_readiness_timer", "driver_undrivable_truck_timers"];

    /// <summary>The drivers the recruitment agencies offer right now.</summary>
    public static IReadOnlyList<Driver> Available(SiiDocument document) =>
    [
        .. document.Single("economy").ArrayOrEmpty("drivers_offer")
            .Select(document.Find)
            .Where(u => u?.Type == "driver_ai")
            .Select(u => Describe(u!, []))
    ];

    /// <summary>Takes an offered driver into a free place of an owned garage. Null if the garage has none.</summary>
    public static bool? Hire(SiiDocument document, string driverId, string garageId)
    {
        var driver = Unit(document, driverId);
        var economy = document.Single("economy");
        var offered = economy.GetArray("drivers_offer").ToList();
        if (!offered.Contains(driverId))
            return false; // already hired, or no longer offered
        var garage = document.Find(garageId) is { Type: "garage" } g
            ? g
            : throw new InvalidDataException($"Garage '{garageId}' is not in the save.");
        var slots = garage.GetArray("drivers").ToList();
        var free = slots.IndexOf("null");
        if (free < 0)
            return null;

        var player = document.Single("player");
        var hired = player.GetArray("drivers").ToList();
        foreach (var key in PlayerArrays.Where(k => player.Get(k) is not null))
        {
            var values = player.GetArray(key).ToList();
            if (values.Count != hired.Count)
                throw new InvalidDataException($"The player list '{key}' does not match the drivers.");
            values.Add("0");
            player.SetArray(key, values);
        }
        hired.Add(driverId);
        player.SetArray("drivers", hired);
        offered.Remove(driverId);
        economy.SetArray("drivers_offer", offered);
        slots[free] = driverId;
        garage.SetArray("drivers", slots);
        var city = garageId["garage.".Length..];
        driver.Change("hometown", city);
        driver.Change("current_city", city);
        return true;
    }

    /// <summary>Sends a hired driver back to the agencies. The truck stays in its garage place.</summary>
    public static bool Fire(SiiDocument document, string driverId)
    {
        var driver = Unit(document, driverId);
        var player = document.Single("player");
        var hired = player.GetArray("drivers").ToList();
        var at = hired.IndexOf(driverId);
        if (at < 0)
            return false;
        foreach (var key in PlayerArrays.Where(k => player.Get(k) is not null))
        {
            var values = player.GetArray(key).ToList();
            if (values.Count != hired.Count)
                throw new InvalidDataException($"The player list '{key}' does not match the drivers.");
            values.RemoveAt(at);
            player.SetArray(key, values);
        }
        hired.RemoveAt(at);
        player.SetArray("drivers", hired);
        foreach (var garage in document.Units.Where(u => u.Type == "garage"))
        {
            var slots = garage.ArrayOrEmpty("drivers").ToList();
            var slot = slots.IndexOf(driverId);
            if (slot < 0)
                continue;
            slots[slot] = "null";
            garage.SetArray("drivers", slots);
        }
        var economy = document.Single("economy");
        var offered = economy.GetArray("drivers_offer").ToList();
        offered.Add(driverId);
        economy.SetArray("drivers_offer", offered);
        driver.Change("hometown", "\"\"");
        driver.Change("current_city", "\"\"");
        driver.Change("state", "1"); // as the offered drivers are
        driver.Change("on_duty_timer", "0");
        return true;
    }

    private static Driver Describe(SiiUnit unit, List<SiiUnit> garages)
    {
        var garage = "";
        var slot = -1;
        var hasTruck = false;
        foreach (var g in garages)
        {
            var at = g.ArrayOrEmpty("drivers").ToList().IndexOf(unit.Id);
            if (at < 0)
                continue;
            garage = g.Id["garage.".Length..];
            slot = at;
            var trucks = g.ArrayOrEmpty("vehicles");
            hasTruck = at < trucks.Count && trucks[at] != "null";
            break;
        }
        int Number(string key) => int.Parse(unit.Get(key) ?? "0");
        return new Driver(unit.Id,
            new DriverSkills(Number("adr"), Number("long_dist"), Number("heavy"), Number("fragile"), Number("urgent"), Number("mechanical")),
            uint.Parse(unit.Get("experience_points") ?? "0"), garage, slot, unit.Get("current_city")?.Trim('"') ?? "", hasTruck);
    }

    private static SiiUnit Unit(SiiDocument document, string id) =>
        document.Find(id) is { Type: "driver_ai" } driver
            ? driver
            : throw new InvalidDataException($"Driver '{id}' is not in the save.");
}
