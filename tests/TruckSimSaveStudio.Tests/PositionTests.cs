using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public class PositionTests
{
    private const string Place = "(&c74f2dcf, &c180fc6b, &c6833efc) (&bf7d0832; &b9835376, &3e1b7390, &3b30a1f1)";

    private static SiiDocument Save(string truck) => SiiDocument.Parse($$"""
        SiiNunit
        {
        player : _nameless.1 {
         truck_placement: {{truck}}
         trailer_placement: (1, 2, 3) (1; 0, 0, 0)
         slave_trailer_placements: 1
         slave_trailer_placements[0]: (4, 5, 6) (1; 0, 0, 0)
        }
        }
        """);

    [Fact]
    public void Position_is_taken_from_one_save_and_put_into_another()
    {
        var position = Positions.Parse(Positions.ToJson(Positions.Read(Save(Place), "Depot", "ets2")!));
        Assert.Equal(-53037, Positions.Coordinates(position).X, 1f);

        var target = Save("(0, 0, 0) (1; 0, 0, 0)");
        Assert.Null(Positions.Read(target, "x", "ets2"));
        Positions.Apply(target, position);

        var player = SiiDocument.Parse(target.ToString()).Units.Single();
        Assert.Equal(Place, player.Get("truck_placement"));
        Assert.Equal("(0, 0, 0) (1; 0, 0, 0)", player.Get("trailer_placement"));
        Assert.Equal(["(0, 0, 0) (1; 0, 0, 0)"], player.GetArray("slave_trailer_placements"));
    }

    [Theory]
    [InlineData("(0, 0, 0) (1; 0, 0, 0)")]                 // nowhere
    [InlineData("(9999999, 0, 0) (1; 0, 0, 0)")]           // outside the world
    [InlineData("(&7fc00000, 0, 0) (1; 0, 0, 0)")]         // not a number
    [InlineData("(1, 2, 3) (1; 0, 0, 0)\n job: null")]     // a second line
    [InlineData("(1, 2, 3) (1; 0, 0, 0)\n")]
    public void Bad_positions_are_refused(string placement) =>
        Assert.Throws<InvalidDataException>(() => Positions.Apply(
            Save(Place), new TruckPosition(Positions.Format, 1, "a", "ets2", placement)));
}
