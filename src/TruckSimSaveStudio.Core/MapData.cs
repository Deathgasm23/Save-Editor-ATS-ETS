namespace TruckSimSaveStudio.Core;

public sealed record Dealer(string City, string Brand);

public sealed record CityInfo(string Name, string Country);

/// <summary>What the scanner read from the installed game.</summary>
public sealed record MapData(
    IReadOnlyList<string> Items, IReadOnlySet<string> Roads, IReadOnlyList<Dealer> Dealers,
    IReadOnlyList<string> Agencies, IReadOnlyDictionary<string, CityInfo> Cities, IReadOnlyDictionary<string, string> Stations)
{
    /// <summary>The roads of the game map, as straight pieces.</summary>
    public IReadOnlyList<(float X1, float Z1, float X2, float Z2)> Lines { get; init; } = [];

    /// <summary>Where the service station of each city is: x grows east, z grows south.</summary>
    public IReadOnlyDictionary<string, (float X, float Z)> Points { get; init; } = new Dictionary<string, (float, float)>();

    /// <summary>
    /// Lines: "I uid type", "D city brand", "A city -", "C city country name", "S city x y z qw qx qy qz", "R x1 z1 x2 z2".
    /// Stations hold the placement a truck gets there.
    /// </summary>
    public static MapData Parse(IEnumerable<string> lines)
    {
        var items = new List<string>();
        var roads = new HashSet<string>();
        var dealers = new List<Dealer>();
        var agencies = new List<string>();
        var cities = new Dictionary<string, CityInfo>();
        var stations = new Dictionary<string, string>();
        var points = new Dictionary<string, (float, float)>();
        var drawn = new List<(float, float, float, float)>();
        foreach (var line in lines)
        {
            var p = line.Split(' ', 4);
            switch (p[0])
            {
                case "I" when p.Length == 3:
                    items.Add(p[1]);
                    if (p[2] == "Road")
                        roads.Add(p[1]);
                    break;
                case "D" when p.Length == 3:
                    dealers.Add(new Dealer(p[1], p[2] == "-" ? "" : p[2]));
                    break;
                case "A" when p.Length == 3:
                    agencies.Add(p[1]);
                    break;
                case "C" when p.Length == 4:
                    cities[p[1]] = new CityInfo(p[3], p[2]);
                    break;
                case "R" when line.Split(' ') is { Length: 5 } r:
                    var e = r.Skip(1).Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    drawn.Add((e[0], e[1], e[2], e[3]));
                    break;
                case "S" when line.Split(' ') is { Length: 9 } s:
                    var v = s.Skip(2).Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    stations[s[1]] = Driven.Write(new(v[0], v[1], v[2]), new(v[4], v[5], v[6], v[3]));
                    points[s[1]] = (v[0], v[2]);
                    break;
                default:
                    throw new InvalidDataException($"Unexpected line in the map cache: {line}");
            }
        }
        return items.Count > 0 ? new MapData(items, roads, dealers, agencies, cities, stations) { Points = points, Lines = drawn }
            : throw new InvalidDataException("The map cache is empty.");
    }
}
