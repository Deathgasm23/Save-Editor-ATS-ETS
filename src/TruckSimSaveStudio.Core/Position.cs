using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>A place and heading of the truck, kept exactly as the save writes it.</summary>
public sealed record TruckPosition(string Format, int Version, string Name, string Game, string Placement)
{
    public override string ToString() => Name;
}

public static partial class Positions
{
    public const string Format = "trucksim-truck-position";
    private const string Nowhere = "(0, 0, 0) (1; 0, 0, 0)";

    /// <summary>Where the truck is, or null if the save holds no position (a fresh start, or no truck).</summary>
    public static TruckPosition? Read(SiiDocument document, string name, string game) =>
        Current(document) is { } placement && placement != Nowhere
            ? Validate(new TruckPosition(Format, 1, name, game, placement))
            : null;

    /// <summary>Whether this save has a place where a truck position can be written.</summary>
    public static bool CanApply(SiiDocument document) => Current(document) is not null;

    /// <summary>
    /// Puts the truck there. An attached trailer moves with it; in the old fields, trailers are reset so the game
    /// places them behind the truck.
    /// </summary>
    public static void Apply(SiiDocument document, TruckPosition position)
    {
        Validate(position);
        if (!CanApply(document))
            throw new InvalidDataException("This save has no truck position.");
        var player = document.Single("player");
        if (Driven.Unit(document) is { } unit && Driven.Vehicles(document).Truck is not null)
        {
            var before = unit.Get("stored_vehicle_placement")!;
            if (unit.Get("stored_trailer_placements") is not null)
            {
                // Worked out first, so a damaged value leaves the save untouched.
                var moved = unit.GetArray("stored_trailer_placements")
                    .Select(t => t == Nowhere || before == Nowhere ? Nowhere : Driven.Follow(t, before, position.Placement))
                    .ToList();
                unit.SetArray("stored_trailer_placements", moved);
            }
            unit.Set("stored_vehicle_placement", position.Placement);
        }
        if (player.Get("truck_placement") is null)
            return;
        player.Set("truck_placement", position.Placement);
        player.Change("trailer_placement", Nowhere);
        if (player.Get("slave_trailer_placements") is not null)
        {
            var count = player.GetArray("slave_trailer_placements").Count;
            player.SetArray("slave_trailer_placements", [.. Enumerable.Repeat(Nowhere, count)]);
        }
    }

    private static string? Current(SiiDocument document) => Driven.Unit(document) is { } unit
        ? Driven.Vehicles(document).Truck is null ? null : unit.Get("stored_vehicle_placement")
        : document.Single("player").Get("truck_placement");

    /// <summary>World coordinates in metres: east and south.</summary>
    public static (float X, float Z) Coordinates(TruckPosition position)
    {
        var values = Values(position.Placement);
        return (values[0], values[2]);
    }

    public static string ToJson(TruckPosition position) => JsonSerializer.Serialize(position, Gps.Json);

    public static string ToJson(IReadOnlyList<TruckPosition> positions) => JsonSerializer.Serialize(positions, Gps.Json);

    public static TruckPosition Parse(string json) => Validate(Gps.Deserialize<TruckPosition>(json, 4096));

    public static IReadOnlyList<TruckPosition> ParseLibrary(string json) =>
        [.. Gps.Deserialize<TruckPosition[]>(json, Gps.MaxTextLength).Select(Validate)];

    internal static TruckPosition Validate(TruckPosition position)
    {
        if (position is null || position.Format != Format || position.Version != 1)
            throw new InvalidDataException("This is not a supported truck position.");
        if (position.Game is not ("ets2" or "ats") || position.Name.Length > 80)
            throw new InvalidDataException("The position has an unknown game or a name over 80 characters.");
        var v = Values(position.Placement);
        // A wrong place drops the truck out of the world, so it must look like one the game could have written.
        if (position.Placement == Nowhere || v.Any(n => !float.IsFinite(n))
            || MathF.Abs(v[0]) > 200_000 || MathF.Abs(v[1]) > 5_000 || MathF.Abs(v[2]) > 200_000
            || v.Skip(3).Any(n => MathF.Abs(n) > 1.001f))
            throw new InvalidDataException("The position is outside the world.");
        return position;
    }

    private static float[] Values(string placement)
    {
        var match = Shape().Match(placement);
        if (!match.Success)
            throw new InvalidDataException("The position is not written the way the game writes it.");
        // "&xxxxxxxx" is the raw bits of a float; whole numbers are written in decimal.
        return
        [
            .. match.Groups.Values.Skip(1).Select(g => g.Value.StartsWith('&')
                ? BitConverter.UInt32BitsToSingle(uint.Parse(g.ValueSpan[1..], NumberStyles.HexNumber))
                : float.Parse(g.ValueSpan, CultureInfo.InvariantCulture))
        ];
    }

    private const string Number = @"(&[0-9a-f]{8}|-?\d{1,8})";

    [GeneratedRegex($@"^\({Number}, {Number}, {Number}\) \({Number}; {Number}, {Number}, {Number}\)\z")]
    private static partial Regex Shape();
}
