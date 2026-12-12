using System.Text.Json;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>What the members of a convoy share: where to start and which way to go. Either may be missing.</summary>
public sealed record ConvoyPack(string Format, int Version, string Name, string Game, Route? Route, TruckPosition? Position);

public static class ConvoyPacks
{
    public const string Format = "trucksim-convoy-pack";

    public static ConvoyPack From(SiiDocument document, string name, string game)
    {
        var route = Gps.Read(document, name, game);
        return Validate(new ConvoyPack(Format, 1, name, game,
            route.Points.Count + route.Avoid.Count > 0 ? route : null,
            Positions.Read(document, name, game)));
    }

    public static void Apply(SiiDocument document, ConvoyPack pack)
    {
        Validate(pack);
        // Both targets are checked first, so that a save is never left with half a pack.
        if (pack.Route is not null && document.Single("economy").Get("stored_gps_ahead_waypoints") is null
            || pack.Position is not null && document.Single("player").Get("truck_placement") is null)
            throw new InvalidDataException("This save cannot take everything in the pack.");
        if (pack.Route is not null)
            Gps.Apply(document, pack.Route);
        if (pack.Position is not null)
            Positions.Apply(document, pack.Position);
    }

    public static string ToJson(ConvoyPack pack) => JsonSerializer.Serialize(pack, Gps.Json);

    public static ConvoyPack Parse(string json) => Validate(Gps.Deserialize<ConvoyPack>(json, Gps.MaxTextLength));

    private static ConvoyPack Validate(ConvoyPack pack)
    {
        if (pack.Format != Format || pack.Version != 1)
            throw new InvalidDataException("This is not a supported convoy pack.");
        if (pack.Game is not ("ets2" or "ats") || pack.Name.Length > 80)
            throw new InvalidDataException("The pack has an unknown game or a name over 80 characters.");
        if (pack.Route is null && pack.Position is null)
            throw new InvalidDataException("The pack has neither a route nor a start position.");
        if (pack.Route is not null && Gps.Validate(pack.Route).Game != pack.Game
            || pack.Position is not null && Positions.Validate(pack.Position).Game != pack.Game)
            throw new InvalidDataException("The pack mixes the two games.");
        return pack;
    }
}
