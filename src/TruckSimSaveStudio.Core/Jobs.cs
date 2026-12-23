using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

public sealed record Depot(string Id, string Company, string City, int Offers);

public sealed record JobOffer(string Target, string Cargo, int Distance, int Expires);

/// <summary>
/// The freight market. A job is made by rewriting an offer the origin already has, with a cargo and trailer
/// combination another offer of the same save uses, so nothing is invented.
/// </summary>
public static class Jobs
{
    private const int ThreeDays = 3 * 24 * 60; // the game clock counts minutes

    /// <summary>The fields that have to agree with each other: they are copied together.</summary>
    private static readonly string[] Load =
        ["cargo", "company_truck", "trailer_variant", "trailer_definition", "units_count", "fill_ratio", "trailer_place"];

    public static IReadOnlyList<Depot> Depots(SiiDocument document) =>
    [
        .. from unit in document.Units
           where unit.Type == "company" && unit.Id.StartsWith("company.volatile.", StringComparison.Ordinal)
           let parts = unit.Id.Split('.')
           where parts.Length == 4
           select new Depot(unit.Id, parts[2], parts[3], unit.ArrayOrEmpty("job_offer").Count)
    ];

    public static IReadOnlyList<string> Cargos(SiiDocument document) =>
        [.. Offered(document).Select(u => u.Get("cargo")!).Distinct().Order()];

    public static IReadOnlyList<JobOffer> Offers(SiiDocument document, string depotId) =>
    [
        .. from id in Unit(document, depotId).ArrayOrEmpty("job_offer")
           let offer = document.Find(id)
           where offer is not null && Target(offer).Length > 0
           select new JobOffer(Target(offer), offer.Get("cargo")!,
               int.Parse(offer.Get("shortest_distance_km") ?? "0"), int.Parse(offer.Get("expiration_time") ?? "0"))
    ];

    /// <summary>The route length of a real offer between the same two cities, preferring the same companies.</summary>
    public static int? KnownDistance(SiiDocument document, string originId, string destinationId)
    {
        var target = Name(destinationId);
        var city = target[target.LastIndexOf('.')..];
        var here = originId[originId.LastIndexOf('.')..];
        var offers = Depots(document).Where(d => d.Id.EndsWith(here, StringComparison.Ordinal))
            .OrderByDescending(d => d.Id == originId)
            .SelectMany(d => Unit(document, d.Id).ArrayOrEmpty("job_offer")).Select(document.Find)
            .Where(o => o is not null && Target(o).EndsWith(city, StringComparison.Ordinal)).ToList();
        var best = offers.FirstOrDefault(o => Target(o!) == target) ?? offers.FirstOrDefault();
        return int.TryParse(best?.Get("shortest_distance_km"), out var km) && km > 0 ? km : null;
    }

    public static void Create(SiiDocument document, string originId, string destinationId, string cargo, int urgency,
        int distanceKm)
    {
        if (originId == destinationId)
            throw new InvalidOperationException("Choose two different places.");
        if (urgency is < 0 or > 2 || distanceKm is <= 0 or > 20000)
            throw new ArgumentOutOfRangeException(urgency is < 0 or > 2 ? nameof(urgency) : nameof(distanceKm));
        Unit(document, destinationId);
        var offers = Unit(document, originId).ArrayOrEmpty("job_offer");
        var offer = (offers.Count > 0 ? document.Find(offers[0]) : null)
            ?? throw new InvalidOperationException("This place offers no jobs that could be replaced.");
        // The most common way this cargo is carried in the save.
        var template = Offered(document).Where(u => u.Get("cargo") == cargo)
            .GroupBy(u => u.Get("trailer_definition"))
            .OrderByDescending(g => g.Count()).FirstOrDefault()?.First()
            ?? throw new InvalidOperationException("No offer in this save carries that cargo.");
        var now = int.Parse(document.Single("economy").Get("game_time")
            ?? throw new InvalidDataException("The save has no game time."));

        foreach (var key in Load)
            if (template.Get(key) is { } value)
                offer.Change(key, value);
        offer.Change("target", $"\"{Name(destinationId)}\"");
        offer.Change("expiration_time", (now + ThreeDays).ToString());
        offer.Change("urgency", urgency.ToString());
        offer.Change("shortest_distance_km", distanceKm.ToString());
        offer.Change("ferry_time", "0");
        offer.Change("ferry_price", "0");
    }

    /// <summary>"company.volatile.primel.groningen" is written "primel.groningen" in an offer.</summary>
    private static string Name(string depotId) => depotId["company.volatile.".Length..];

    private static string Target(SiiUnit offer) => offer.Get("target")?.Trim('"') ?? "";

    private static IEnumerable<SiiUnit> Offered(SiiDocument document) =>
        document.Units.Where(u => u.Type == "job_offer_data" && Target(u).Length > 0 && u.Get("cargo") is not (null or "null"));

    private static SiiUnit Unit(SiiDocument document, string id) =>
        document.Find(id) is { Type: "company" } unit
            ? unit
            : throw new InvalidDataException($"Company '{id}' is not in the save.");
}
