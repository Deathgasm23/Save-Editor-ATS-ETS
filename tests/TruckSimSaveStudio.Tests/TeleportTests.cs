using System.Numerics;
using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public class TeleportTests
{
    private const string Nowhere = "(0, 0, 0) (1; 0, 0, 0)";

    // Two owned trucks in two garages; the first is driven, with a trailer 10 m behind it.
    private static SiiDocument Save(string otherDriver = "null") => SiiDocument.Parse($$"""
        SiiNunit
        {
        player : _nameless.1 {
         assigned_vehicles: _nameless.2
         trucks: 2
         trucks[0]: _nameless.a
         trucks[1]: _nameless.b
         truck_placement: (100, 0, 100) (1; 0, 0, 0)
         trailer_placement: (0, 0, 0) (1; 0, 0, 0)
         assigned_truck: null
        }
        player_vehicles : _nameless.2 {
         vehicle: _nameless.a
         stored_vehicle_placement: (1000, 5, 2000) (1; 0, 0, 0)
         trailer: _nameless.t
         stored_trailer_placements: 1
         stored_trailer_placements[0]: (1000, 5, 2010) (1; 0, 0, 0)
        }
        garage : garage.x {
         vehicles: 1
         vehicles[0]: _nameless.a
         drivers: 1
         drivers[0]: driver.player
        }
        garage : garage.y {
         vehicles: 1
         vehicles[0]: _nameless.b
         drivers: 1
         drivers[0]: {{otherDriver}}
        }
        }
        """);

    [Fact]
    public void The_place_of_the_driven_truck_is_read_not_the_old_field()
    {
        var here = Positions.Read(Save(), "here", "ets2")!;
        Assert.Equal((1000f, 2000f), Positions.Coordinates(here));
        Assert.Equal(("_nameless.a", "_nameless.t"), Driven.Vehicles(Save()));
    }

    [Fact]
    public void The_trailer_keeps_its_place_behind_a_turned_truck()
    {
        var save = Save();
        var about = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI); // the destination faces the other way
        var there = new TruckPosition(Positions.Format, 1, "there", "ets2", Driven.Write(new(-500, 20, 300), about));

        Positions.Apply(save, there);

        var unit = SiiDocument.Parse(save.ToString()).Find("_nameless.2")!;
        Assert.Equal(there.Placement, unit.Get("stored_vehicle_placement"));
        var trailer = Positions.Coordinates(there with { Placement = unit.GetArray("stored_trailer_placements")[0] });
        Assert.Equal(-500, trailer.X, 0.01f);
        Assert.Equal(290, trailer.Z, 0.01f);
    }

    [Fact]
    public void Taking_another_truck_trades_the_garage_places()
    {
        var save = Save();

        Driven.TakeTruck(save, "_nameless.b");

        Assert.Equal(("_nameless.b", "_nameless.t"), Driven.Vehicles(save));
        Assert.Equal(["_nameless.b"], save.Find("garage.x")!.GetArray("vehicles"));
        Assert.Equal(["_nameless.a"], save.Find("garage.y")!.GetArray("vehicles"));
    }

    [Fact]
    public void A_truck_with_a_hired_driver_is_not_taken()
    {
        var save = Save("driver.7");
        var before = save.ToString();

        Assert.Throws<InvalidDataException>(() => Driven.TakeTruck(save, "_nameless.b"));
        Assert.Equal(before, save.ToString());
    }

    [Fact]
    public void Service_stations_come_from_the_scan()
    {
        var map = MapData.Parse(["I 1 Road", "S aalborg 10.5 1 -20 1 0 0 0", "R 0 0 5 -5"]);

        Assert.Equal([(0f, 0f, 5f, -5f)], map.Lines);

        Assert.Equal("(&41280000, 1, -20) (1; 0, 0, 0)", map.Stations["aalborg"]);
    }
}
