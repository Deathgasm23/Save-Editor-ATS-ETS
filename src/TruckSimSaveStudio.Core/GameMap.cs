using System.Text.RegularExpressions;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>The installed game and the explored part of its map.</summary>
public static partial class GameMap
{
    /// <summary>Adds map items to the explored list. Nothing already there is removed.</summary>
    public static BulkResult Discover(SiiDocument document, IEnumerable<string> uids)
    {
        var economy = document.Single("economy");
        var items = economy.GetArray("discovered_items").ToList();
        var known = items.ToHashSet();
        var result = BulkResult.Apply(uids, uid =>
        {
            if (!ulong.TryParse(uid, out _))
                throw new InvalidDataException($"'{uid}' is not a map item id.");
            if (!known.Add(uid))
                return false;
            items.Add(uid);
            return true;
        });
        if (result.Modified > 0)
            economy.SetArray("discovered_items", items);
        return result;
    }

    public const string Dealers = "unlocked_dealers", Agencies = "unlocked_recruitments";

    /// <summary>Cities whose dealer or agency is already discovered.</summary>
    public static IReadOnlySet<string> Unlocked(SiiDocument document, string list) =>
        document.Single("economy").ArrayOrEmpty(list).ToHashSet();

    public static BulkResult SetUnlocked(SiiDocument document, string list, IEnumerable<string> cities, bool unlocked)
    {
        var economy = document.Single("economy");
        var names = economy.GetArray(list).ToList();
        var result = BulkResult.Apply(cities, city =>
        {
            if (names.Contains(city) == unlocked)
                return false;
            if (city.Length == 0 || !city.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
                throw new InvalidDataException($"'{city}' is not a city name.");
            if (unlocked)
                names.Add(city);
            else
                names.Remove(city);
            return true;
        });
        if (result.Modified > 0)
            economy.SetArray(list, names);
        return result;
    }

    /// <summary>Library folders listed in Steam's libraryfolders.vdf.</summary>
    public static IReadOnlyList<string> SteamLibraries(string vdf) =>
        [.. PathLine().Matches(vdf).Select(m => m.Groups[1].Value.Replace(@"\\", @"\"))];

    [GeneratedRegex("\"path\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\"")]
    private static partial Regex PathLine();
}
