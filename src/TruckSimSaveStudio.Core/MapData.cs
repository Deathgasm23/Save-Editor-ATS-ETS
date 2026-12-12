namespace TruckSimSaveStudio.Core;

public sealed record Dealer(string City, string Brand);

public sealed record CityInfo(string Name, string Country);

/// <summary>What the scanner read from the installed game.</summary>
public sealed record MapData(
    IReadOnlyList<string> Items, IReadOnlySet<string> Roads, IReadOnlyList<Dealer> Dealers,
    IReadOnlyList<string> Agencies, IReadOnlyDictionary<string, CityInfo> Cities)
{
    /// <summary>Lines: "I uid type", "D city brand", "A city -", "C city country name".</summary>
    public static MapData Parse(IEnumerable<string> lines)
    {
        var items = new List<string>();
        var roads = new HashSet<string>();
        var dealers = new List<Dealer>();
        var agencies = new List<string>();
        var cities = new Dictionary<string, CityInfo>();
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
                default:
                    throw new InvalidDataException($"Unexpected line in the map cache: {line}");
            }
        }
        return items.Count > 0 ? new MapData(items, roads, dealers, agencies, cities)
            : throw new InvalidDataException("The map cache is empty.");
    }
}
