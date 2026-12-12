using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public class ConvoyTests
{
    private static SiiDocument Save(string waypoint, string truck, bool hasPlacement = true) => SiiDocument.Parse($$"""
        SiiNunit
        {
        economy : _nameless.1 {
         stored_gps_ahead_waypoints: 1
         stored_gps_ahead_waypoints[0]: _nameless.3
        }
        player : _nameless.4 {
         {{(hasPlacement ? "truck_placement" : "other")}}: {{truck}}
        }
        gps_waypoint_storage : _nameless.3 {
         nav_node_position: {{waypoint}}
         direction: any
        }
        }
        """);

    [Fact]
    public void Pack_carries_the_route_and_the_start_to_another_save()
    {
        var leader = Save("(100, 0, 200)", "(1, 2, 3) (1; 0, 0, 0)");
        var pack = ConvoyPacks.Parse(ConvoyPacks.ToJson(ConvoyPacks.From(leader, "Sunday", "ets2")));
        var member = Save("(5, 5, 5)", "(9, 9, 9) (1; 0, 0, 0)");

        ConvoyPacks.Apply(member, pack);

        Assert.Equal(100, Gps.Read(member, "x", "ets2").Points.Single().X);
        Assert.Equal("(1, 2, 3) (1; 0, 0, 0)", Positions.Read(member, "x", "ets2")!.Placement);
    }

    [Fact]
    public void A_save_that_cannot_take_the_position_is_not_changed_at_all()
    {
        var pack = ConvoyPacks.From(Save("(100, 0, 200)", "(1, 2, 3) (1; 0, 0, 0)"), "a", "ets2");
        var member = Save("(5, 5, 5)", "x", hasPlacement: false);
        var before = member.ToString();

        Assert.Throws<InvalidDataException>(() => ConvoyPacks.Apply(member, pack));
        Assert.Equal(before, member.ToString());
    }

    [Theory]
    [InlineData("""{"format":"trucksim-convoy-pack","version":1,"name":"a","game":"ets2","route":null,"position":null}""")]
    [InlineData("""{"format":"trucksim-convoy-pack","version":1,"name":"a","game":"ets2","route":{"format":"x","version":1,"name":"a","game":"ets2","points":[],"avoid":[]},"position":null}""")]
    [InlineData("""{"format":"trucksim-convoy-pack","version":1,"name":"a","game":"ets2","route":null,"position":{"format":"trucksim-truck-position","version":1,"name":"a","game":"ats","placement":"(1, 2, 3) (1; 0, 0, 0)"}}""")]
    public void Bad_packs_are_refused(string json) =>
        Assert.Throws<InvalidDataException>(() => ConvoyPacks.Parse(json));
}
