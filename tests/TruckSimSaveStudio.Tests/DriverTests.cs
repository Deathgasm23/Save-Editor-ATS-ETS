using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public sealed class DriverTests
{
    private const string Sample =
        "SiiNunit\n{\n" +
        "economy : e {\n unlocked_dealers: 1\n unlocked_dealers[0]: berlin\n}\n" +
        "player : p {\n drivers: 2\n drivers[0]: me\n drivers[1]: d\n}\n" +
        "driver_player : me {\n}\n" +
        "driver_ai : d {\n adr: 1\n long_dist: 2\n heavy: 0\n fragile: 0\n urgent: 0\n mechanical: 0\n hometown: berlin\n" +
        " current_city: praha\n experience_points: 50\n}\n" +
        "garage : garage.berlin {\n vehicles: 2\n vehicles[0]: t\n vehicles[1]: null\n drivers: 2\n drivers[0]: d\n drivers[1]: null\n}\n" +
        "garage : garage.praha {\n vehicles: 1\n vehicles[0]: null\n drivers: 1\n drivers[0]: null\n}\n" +
        "}\n";

    private static SiiDocument Document() => SiiDocument.Parse(Sample);

    [Fact]
    public void Hired_drivers_exclude_the_player_and_can_be_maxed()
    {
        var document = Document();
        var driver = Assert.Single(Drivers.Hired(document));
        Assert.Equal(("berlin", 0, true, false), (driver.Garage, driver.Slot, driver.HasTruck, driver.Maxed));

        Assert.Equal(1, Drivers.SetSkills(document, ["d"], DriverSkills.Max).Modified);
        Assert.Equal(1, Drivers.SetExperience(document, ["d"], 1000).Modified);
        Assert.Equal((true, 1000u), (Drivers.Hired(document)[0].Maxed, Drivers.Hired(document)[0].Experience));
        Assert.Throws<ArgumentOutOfRangeException>(() => Drivers.SetSkills(document, ["d"], DriverSkills.Max with { Eco = 7 }));
    }

    [Fact]
    public void Moving_a_driver_frees_the_old_slot()
    {
        var document = Document();
        Assert.True(Drivers.Move(document, "d", "garage.praha"));
        Assert.Equal(["null", "null"], document.Find("garage.berlin")!.GetArray("drivers"));
        Assert.Equal(["d"], document.Find("garage.praha")!.GetArray("drivers"));
        Assert.Equal("praha", document.Find("d")!.Get("hometown"));
        Assert.False(Drivers.Move(document, "d", "garage.praha"));
        Assert.Equal(["t", "null"], document.Find("garage.berlin")!.GetArray("vehicles"));
    }

    [Fact]
    public void Dealers_are_discovered_once_and_can_be_reset()
    {
        var document = Document();
        Assert.Equal(new BulkResult(2, 1, 1, 0), GameMap.SetUnlocked(document, GameMap.Dealers, ["berlin", "praha"], true));
        GameMap.SetUnlocked(document, GameMap.Dealers, ["praha"], false);
        Assert.Equal(Sample, document.ToString());
    }

    [Fact]
    public void The_map_cache_is_parsed_and_garbage_is_refused()
    {
        var map = MapData.Parse(["I 1 Road", "I 2 Prefab", "D berlin scania", "A praha -", "C berlin germany New Berlin"]);
        Assert.Equal((2, 1, "scania", "New Berlin"), (map.Items.Count, map.Roads.Count, map.Dealers[0].Brand, map.Cities["berlin"].Name));
        Assert.Throws<InvalidDataException>(() => MapData.Parse(["x"]));
    }
}
