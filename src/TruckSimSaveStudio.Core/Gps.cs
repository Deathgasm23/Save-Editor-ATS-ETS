using System.Text.Json;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>A GPS point as the save stores it: fixed-point world coordinates.</summary>
public sealed record Waypoint(int X, int Y, int Z, string Direction);

public sealed record Route(
    string Format, int Version, string Name, string Game, IReadOnlyList<Waypoint> Points, IReadOnlyList<Waypoint> Avoid)
{
    public override string ToString() => $"{Name} ({Points.Count + Avoid.Count})";
}

/// <summary>The waypoints placed on the in-game map. Multiplayer lists and history are left alone.</summary>
public static class Gps
{
    public const string Format = "trucksim-gps-route";
    public const int MaxPoints = 500;
    internal const int MaxTextLength = 256 * 1024;
    private const string Behind = "stored_gps_behind_waypoints";
    private const string Ahead = "stored_gps_ahead_waypoints";
    private const string Avoided = "stored_gps_avoid_waypoints";
    private const string UnitType = "gps_waypoint_storage";

    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        WriteIndented = true,
    };

    /// <summary>The route in the save: the points already passed, then the ones ahead.</summary>
    public static Route Read(SiiDocument document, string name, string game)
    {
        var economy = document.Single("economy");
        IReadOnlyList<Waypoint> Points(string list) =>
            [.. economy.ArrayOrEmpty(list).Where(id => id != "null").Select(id => ReadPoint(document, id))];
        return new Route(Format, 1, name, game, [.. Points(Behind), .. Points(Ahead)], Points(Avoided));
    }

    /// <summary>Replaces the waypoints of the save; every point of the route is put ahead of the truck.</summary>
    public static void Apply(SiiDocument document, Route route)
    {
        Validate(route);
        var economy = document.Single("economy");
        if (economy.Get(Ahead) is null)
            throw new InvalidDataException("This save has no GPS waypoint list.");

        var old = new[] { Behind, Ahead, Avoided }.SelectMany(economy.ArrayOrEmpty)
            .Where(id => document.Find(id)?.Type == UnitType).ToList();
        var next = 0;
        string[] Add(IReadOnlyList<Waypoint> points) => [.. points.Select(p =>
        {
            string id;
            do id = $"_nameless.7453.5300.{next++:x4}";
            while (document.Find(id) is not null);
            document.Add(economy, UnitType, id,
                [("nav_node_position", $"({p.X}, {p.Y}, {p.Z})"), ("direction", p.Direction)]);
            return id;
        })];

        if (economy.Get(Behind) is not null)
            economy.SetArray(Behind, []);
        economy.SetArray(Ahead, Add(route.Points));
        if (economy.Get(Avoided) is not null || route.Avoid.Count > 0)
            economy.SetArray(Avoided, Add(route.Avoid));
        document.RemoveUnreferenced(old);
    }

    public static string ToJson(Route route) => JsonSerializer.Serialize(route, Json);

    public static string ToJson(IReadOnlyList<Route> routes) => JsonSerializer.Serialize(routes, Json);

    /// <summary>Reads one exported route. Imported text is untrusted: size and contents are checked.</summary>
    public static Route Parse(string json) => Validate(Deserialize<Route>(json, MaxTextLength));

    public static IReadOnlyList<Route> ParseLibrary(string json) =>
        [.. Deserialize<Route[]>(json, 64 * MaxTextLength).Select(Validate)];

    internal static T Deserialize<T>(string json, int limit) where T : class
    {
        if (json.Length > limit)
            throw new InvalidDataException("The data is too large.");
        try
        {
            return JsonSerializer.Deserialize<T>(json, Json) ?? throw new InvalidDataException("Nothing in this data.");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("The data cannot be read: " + e.Message, e);
        }
    }

    internal static Route Validate(Route route)
    {
        if (route is null || route.Format != Format || route.Version != 1)
            throw new InvalidDataException("This is not a supported GPS route.");
        if (route.Game is not ("ets2" or "ats") || route.Name.Length > 80)
            throw new InvalidDataException("The route has an unknown game or a name over 80 characters.");
        var all = route.Points.Concat(route.Avoid).ToList();
        if (all.Count is 0 or > MaxPoints)
            throw new InvalidDataException($"A route needs 1 to {MaxPoints} points.");
        if (all.Any(p => p is null || p.Direction is not ("any" or "forward" or "backward")))
            throw new InvalidDataException("A point of the route is not valid.");
        return route;
    }

    private static Waypoint ReadPoint(SiiDocument document, string id)
    {
        var unit = document.Find(id) is { Type: UnitType } u
            ? u
            : throw new InvalidDataException($"Waypoint '{id}' is not in the save.");
        var parts = unit.Get("nav_node_position")?.Trim('(', ')').Split(',') ?? [];
        if (parts.Length != 3 || !int.TryParse(parts[0], out var x) || !int.TryParse(parts[1], out var y)
            || !int.TryParse(parts[2], out var z))
            throw new InvalidDataException($"Waypoint '{id}' has no readable position.");
        return new Waypoint(x, y, z, unit.Get("direction") ?? "any");
    }
}
