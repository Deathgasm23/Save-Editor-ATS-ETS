using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>
/// The truck being driven. Since 1.62 (vehicles of several kinds) the save keeps it, its place and its trailer in a
/// "player_vehicles" unit; the old fields of "player" are still there but no longer follow the truck.
/// </summary>
public static partial class Driven
{
    public static SiiUnit? Unit(SiiDocument document) =>
        document.Single("player").Get("assigned_vehicles") is { } id && id != "null" ? document.Find(id) : null;

    /// <summary>The truck and trailer in use, or null for each that there is none of.</summary>
    public static (string? Truck, string? Trailer) Vehicles(SiiDocument document)
    {
        var player = document.Single("player");
        string? Value(SiiUnit? unit, string key) => unit?.Get(key) is { } v && v != "null" ? v : null;
        return Unit(document) is { } unit
            ? (Value(unit, "vehicle"), Value(unit, "trailer"))
            : (Value(player, "assigned_truck") ?? Value(player, "my_truck"),
               Value(player, "assigned_trailer") ?? Value(player, "my_trailer"));
    }

    /// <summary>
    /// Puts the player in another truck they own, as taking it over in the game does: the two trucks trade garage
    /// places. An attached trailer goes along.
    /// </summary>
    public static void TakeTruck(SiiDocument document, string truck)
    {
        var player = document.Single("player");
        var unit = Unit(document) ?? throw new InvalidDataException("This save does not say which truck is driven.");
        var current = Vehicles(document).Truck ?? throw new InvalidDataException("No truck is being driven in this save.");
        if (truck == current)
            return;
        var owned = player.GetArray("trucks");
        if (!owned.Contains(truck))
            throw new InvalidDataException("That truck is not yours.");
        if (!owned.Contains(current))
            throw new InvalidDataException("You are driving a truck that is not yours. Finish that job in the game first.");

        var (from, to) = (Slot(document, current), Slot(document, truck));
        var drivers = to.Garage.ArrayOrEmpty("drivers");
        if (to.Index < drivers.Count && drivers[to.Index] != "null")
            throw new InvalidDataException("A hired driver uses that truck. Move the driver in the game first.");
        Put(from.Garage, from.Index, truck);
        Put(to.Garage, to.Index, current);
        foreach (var other in document.Units.Where(u => u.Type == "player_vehicles" && u.Get("vehicle") == current).ToList())
            other.Set("vehicle", truck);
    }

    /// <summary>Moves trailer placements the same way the truck moves, so what is coupled stays coupled.</summary>
    internal static string Follow(string placement, string truckBefore, string truckAfter)
    {
        var (before, after, trailer) = (Read(truckBefore), Read(truckAfter), Read(placement));
        var turn = after.Rotation * Quaternion.Conjugate(before.Rotation);
        return Write(after.Position + Vector3.Transform(trailer.Position - before.Position, turn), turn * trailer.Rotation);
    }

    /// <summary>A placement the way the game writes it: "(x, y, z) (w; x, y, z)".</summary>
    public static string Write(Vector3 p, Quaternion q) =>
        $"({Number(p.X)}, {Number(p.Y)}, {Number(p.Z)}) ({Number(q.W)}; {Number(q.X)}, {Number(q.Y)}, {Number(q.Z)})";

    private static string Number(float value) =>
        value == MathF.Truncate(value) && MathF.Abs(value) < 10_000_000
            ? ((int)value).ToString(CultureInfo.InvariantCulture)
            : $"&{BitConverter.SingleToUInt32Bits(value):x8}";

    private static (Vector3 Position, Quaternion Rotation) Read(string placement)
    {
        var v = Numbers().Matches(placement).Select(m => m.Value.StartsWith('&')
            ? BitConverter.UInt32BitsToSingle(uint.Parse(m.Value.AsSpan(1), NumberStyles.HexNumber))
            : float.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();
        return v.Length == 7 && v.All(float.IsFinite)
            ? (new Vector3(v[0], v[1], v[2]), new Quaternion(v[4], v[5], v[6], v[3]))
            : throw new InvalidDataException("A trailer position is not written the way the game writes it.");
    }

    private static (SiiUnit Garage, int Index) Slot(SiiDocument document, string truck)
    {
        foreach (var garage in document.Units.Where(u => u.Type == "garage"))
            if (garage.ArrayOrEmpty("vehicles").ToList().IndexOf(truck) is >= 0 and var index)
                return (garage, index);
        throw new InvalidDataException("The truck is not in any garage.");
    }

    private static void Put(SiiUnit garage, int index, string truck)
    {
        var slots = garage.GetArray("vehicles").ToList();
        slots[index] = truck;
        garage.SetArray("vehicles", slots);
    }

    [GeneratedRegex(@"&[0-9a-f]{8}|-?\d+")]
    private static partial Regex Numbers();
}

public static class Teleport
{
    /// <summary>Takes over the truck if it is another one, then puts it (with its trailer) at the place.</summary>
    public static void To(SiiDocument document, string truck, TruckPosition place)
    {
        void Run(SiiDocument target)
        {
            Positions.Apply(target, place);
            Driven.TakeTruck(target, truck);
        }

        Run(SiiDocument.Parse(document.ToString())); // tried on a copy, so a refusal leaves the save as it was
        Run(document);
    }
}
