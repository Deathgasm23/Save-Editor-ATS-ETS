using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public class GpsTests
{
    private const string Save = """
        SiiNunit
        {
        economy : _nameless.1 {
         stored_gps_behind_waypoints: 1
         stored_gps_behind_waypoints[0]: _nameless.2
         stored_gps_ahead_waypoints: 1
         stored_gps_ahead_waypoints[0]: _nameless.3
         stored_gps_avoid_waypoints: 0
         stored_gps_waypoints_history: 1
         stored_gps_waypoints_history[0]: _nameless.3
        }

        gps_waypoint_storage : _nameless.2 {
         nav_node_position: (-1702429, 21872, 516058)
         direction: forward
        }

        gps_waypoint_storage : _nameless.3 {
         nav_node_position: (3619563, 18526, 923956)
         direction: any
        }

        }
        """;

    [Fact]
    public void Route_is_read_exported_and_applied_without_breaking_references()
    {
        var document = SiiDocument.Parse(Save);
        var route = Gps.Parse(Gps.ToJson(Gps.Read(document, "Home", "ets2")));
        Assert.Equal([-1702429, 3619563], route.Points.Select(p => p.X));

        Gps.Apply(document, route with { Points = [.. route.Points.Reverse()] });

        var written = SiiDocument.Parse(document.ToString());
        Assert.Equal([3619563, -1702429], Gps.Read(written, "x", "ets2").Points.Select(p => p.X));
        Assert.Null(written.Find("_nameless.2"));     // replaced
        Assert.NotNull(written.Find("_nameless.3"));  // the history still points to it
        Assert.Equal("0", written.Units.Single(u => u.Type == "economy").Get("stored_gps_behind_waypoints"));
    }

    [Theory]
    [InlineData("""not json""")]
    [InlineData("""{"format":"other","version":1,"name":"a","game":"ets2","points":[{"x":1,"y":1,"z":1,"direction":"any"}],"avoid":[]}""")]
    [InlineData("""{"format":"trucksim-gps-route","version":1,"name":"a","game":"ets2","points":[],"avoid":[]}""")]
    [InlineData("""{"format":"trucksim-gps-route","version":1,"name":"a","game":"ets2","points":[null],"avoid":[]}""")]
    [InlineData("""{"format":"trucksim-gps-route","version":1,"name":"a","game":"ets2","points":[{"x":1,"y":1,"direction":"any"}],"avoid":[]}""")]
    [InlineData("""{"format":"trucksim-gps-route","version":1,"name":"a","game":"ets2","points":[{"x":1,"y":1,"z":1,"direction":"any\n }"}],"avoid":[]}""")]
    public void Bad_route_data_is_refused(string json) =>
        Assert.Throws<InvalidDataException>(() => Gps.Parse(json));
}
