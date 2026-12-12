using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public sealed class BulkTests
{
    private const string Sample =
        "SiiNunit\n{\n" +
        "economy : e {\n visited_cities: 1\n visited_cities[0]: berlin\n visited_cities_count: 1\n visited_cities_count[0]: 4\n}\n" +
        "player : p {\n hq_city: berlin\n trucks: 1\n trucks[0]: t\n trailers: 1\n trailers[0]: r1\n assigned_truck: null\n" +
        " my_truck: t\n assigned_trailer: null\n my_trailer: null\n}\n" +
        "company : company.volatile.acme.berlin {\n}\ncompany : company.volatile.acme.praha {\n}\n" +
        "garage : garage.berlin {\n vehicles: 1\n vehicles[0]: t\n drivers: 1\n drivers[0]: driver.1\n trailers: 0\n status: 6\n}\n" +
        "garage : garage.praha {\n vehicles: 0\n drivers: 0\n trailers: 0\n status: 0\n}\n" +
        "vehicle : t {\n engine_wear: &3f000000\n engine_wear_unfixable: &3e800000\n wheels_wear: 2\n wheels_wear[0]: 0\n" +
        " wheels_wear[1]: &3f000000\n fuel_relative: &3e800000\n integrity_odometer: 100\n integrity_odometer_float_part: &3f000000\n" +
        " odometer: 500\n license_plate: \"<color value=FF><b>AB 12|germany\"\n accessories: 1\n accessories[0]: a\n}\n" +
        "vehicle_accessory : a {\n data_path: \"/def/vehicle/truck/scania.s/data.sii\"\n}\n" +
        "trailer : r1 {\n trailer_body_wear: 0\n chassis_wear: 0\n wheels_wear: 0\n slave_trailer: r2\n accessories: 0\n}\n" +
        "trailer : r2 {\n trailer_body_wear: &3f000000\n chassis_wear: 0\n wheels_wear: 0\n slave_trailer: null\n accessories: 0\n}\n" +
        "}\n";

    private static SiiDocument Document() => SiiDocument.Parse(Sample);

    [Fact]
    public void Visiting_adds_every_city_once_and_can_be_undone()
    {
        var document = Document();
        var all = World.Cities(document).Select(c => c.Id).ToList();
        Assert.Equal(["berlin", "praha"], all);

        Assert.Equal(new BulkResult(2, 1, 1, 0), World.SetVisited(document, all, true));
        Assert.All(World.Cities(document), c => Assert.True(c.Visited));
        Assert.Equal(["4", "1"], document.Find("e")!.GetArray("visited_cities_count"));

        World.SetVisited(document, ["praha"], false);
        Assert.Equal(Sample, document.ToString());
    }

    [Fact]
    public void Garages_are_bought_and_maxed_without_moving_anyone()
    {
        var document = Document();
        string[] all = ["garage.berlin", "garage.praha"];

        Assert.Equal(new BulkResult(2, 1, 1, 0), World.Buy(document, all));
        Assert.Equal(new BulkResult(2, 2, 0, 0), World.MaxUpgrade(document, all));
        Assert.Equal(new BulkResult(2, 0, 2, 0), World.BuyAndMaxUpgrade(document, all));

        Assert.All(World.Garages(document), g => Assert.Equal((World.Large, 5), (g.Status, g.Slots)));
        Assert.Equal(["t", "null", "null", "null", "null"], document.Find("garage.berlin")!.GetArray("vehicles"));
        Assert.Equal("driver.1", document.Find("garage.berlin")!.GetArray("drivers")[0]);
        Assert.True(World.SetHeadquarters(document, "garage.praha"));
    }

    [Fact]
    public void Unowned_garage_cannot_be_upgraded_or_made_headquarters()
    {
        var document = Document();

        Assert.Equal(new BulkResult(1, 0, 0, 1), World.MaxUpgrade(document, ["garage.praha"]));
        Assert.False(World.SetHeadquarters(document, "garage.praha"));
        Assert.Equal(Sample, document.ToString());
    }

    [Fact]
    public void Trucks_are_repaired_and_refueled_only_where_asked()
    {
        var document = Document();
        var truck = Assert.Single(Fleet.Trucks(document));
        Assert.Equal(("scania.s", "AB 12", "berlin", "driver.1", 0.5f, 0.25f, true),
            (truck.Model, truck.LicensePlate, truck.Garage, truck.Driver, truck.Damage, truck.Fuel, truck.IsCurrent));

        Fleet.RepairTrucks(document, ["t"], Repair.Damage);
        var damaged = Fleet.Trucks(document)[0];
        Assert.Equal((0f, 0.25f, 100L), (damaged.Damage, damaged.UnfixableWear, damaged.PermanentKm));

        Fleet.RepairTrucks(document, ["t"], Repair.All);
        Fleet.Refuel(document, ["t"], 100);
        var fixedTruck = Fleet.Trucks(document)[0];
        Assert.Equal((0f, 0f, 0L, 1f, 500L),
            (fixedTruck.Damage, fixedTruck.UnfixableWear, fixedTruck.PermanentKm, fixedTruck.Fuel, fixedTruck.Odometer));
        Assert.Equal(new BulkResult(1, 0, 1, 0), Fleet.RepairTrucks(document, ["t"], Repair.All));
    }

    [Fact]
    public void Every_trailer_of_a_combination_is_repaired()
    {
        var document = Document();
        Assert.Equal(0.5f, Assert.Single(Fleet.Trailers(document)).Damage);

        Assert.Equal(new BulkResult(1, 1, 0, 0), Fleet.RepairTrailers(document, ["r1"], Repair.All));
        Assert.Equal("0", document.Find("r2")!.Get("trailer_body_wear"));
    }
}
