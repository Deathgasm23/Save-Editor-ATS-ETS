using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Desktop;

public sealed partial class QuickAction(string key, Func<string> run, bool needsMap = false) : ObservableObject
{
    public string Key { get; } = key;
    public string Label { get; } = Loc.Get(key);
    public bool NeedsMap { get; } = needsMap;

    /// <summary>Does the work on the loaded copy and returns one report line.</summary>
    public Func<string> Run { get; } = run;

    [ObservableProperty] private bool _isChecked;
}

/// <summary>Several operations at once on the same save; the normal Save then writes them with one backup.</summary>
public sealed partial class MainViewModel
{
    private QuickAction[]? _quickActions;

    public QuickAction[] QuickActions => _quickActions ??=
    [
        Bulk("QaRoads", d => GameMap.Discover(d, _map!.Items), needsMap: true),
        Bulk("QaVisit", d => World.SetVisited(d, World.Cities(d).Select(c => c.Id), true)),
        Bulk("QaDealers", d => GameMap.SetUnlocked(d, GameMap.Dealers, _map!.Dealers.Select(x => x.City).Distinct(), true), needsMap: true),
        Bulk("QaAgencies", d => GameMap.SetUnlocked(d, GameMap.Agencies, _map!.Agencies, true), needsMap: true),
        Bulk("QaGarages", d => World.BuyAndMaxUpgrade(d, World.Garages(d).Select(g => g.Id))),
        Bulk("QaDriverSkills", d => Drivers.SetSkills(d, Drivers.Hired(d).Select(x => x.Id), DriverSkills.Max)),
        Bulk("QaTrucks", d => RestoreTrucks(d, [.. Fleet.Trucks(d).Select(t => t.Id)])),
        Bulk("QaRepairTrucks", d => Fleet.RepairTrucks(d, Fleet.Trucks(d).Select(t => t.Id), Repair.Damage)),
        Bulk("QaRefuel", d => Fleet.Refuel(d, Fleet.Trucks(d).Select(t => t.Id), 100)),
        Bulk("QaTrailers", d => Fleet.RepairTrailers(d, Fleet.Trailers(d).Select(t => t.Id), Repair.All)),
        new QuickAction("MaxSkills", () =>
        {
            MaxSkills();
            return Loc.Get("MaxSkills");
        }),
        new QuickAction("QaMoney", () => SetNumber("QaMoney", QuickMoney, v => Money = v)),
        new QuickAction("QaXp", () => SetNumber("QaXp", QuickXp, v => Experience = v)),
    ];

    [ObservableProperty] private string _quickMoney = "10000000";
    [ObservableProperty] private string _quickXp = "100000";
    [ObservableProperty] private string _quickReport = "";

    private static BulkResult RestoreTrucks(SiiDocument document, IReadOnlyList<string> ids)
    {
        var repaired = Fleet.RepairTrucks(document, ids, Repair.All);
        var refueled = Fleet.Refuel(document, ids, 100);
        var modified = Math.Max(repaired.Modified, refueled.Modified);
        return repaired with { Modified = modified, AlreadyDone = repaired.Selected - modified };
    }

    private QuickAction Bulk(string key, Func<SiiDocument, BulkResult> operation, bool needsMap = false) => new(key, () =>
    {
        var result = operation(_save!.Document);
        if (result.Modified > 0)
            _changes.Add($"{Loc.Get(key)}: {result.Modified}");
        return Loc.Get("Result", Loc.Get(key), result.Selected, result.Modified, result.AlreadyDone, result.Skipped);
    }, needsMap);

    private static string SetNumber(string key, string text, Action<string> set)
    {
        if (!uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            throw new FormatException(Loc.Get("InvalidNumber"));
        set(value.ToString(CultureInfo.InvariantCulture));
        return $"{Loc.Get(key)}: {value:N0}";
    }

    [RelayCommand]
    private void CheckQuick(string keys)
    {
        // "*" checks everything, "" nothing, otherwise a preset list of keys.
        var wanted = keys.Split(',');
        foreach (var action in QuickActions)
            action.IsChecked = keys == "*" || wanted.Contains(action.Key);
    }

    [RelayCommand]
    private Task ApplyQuick() => RunActions([.. QuickActions.Where(a => a.IsChecked)]);

    [RelayCommand]
    private Task DiscoverEverything() => RunActions([.. QuickActions.Where(a => a.Key is "QaRoads" or "QaVisit" or "QaDealers" or "QaAgencies")]);

    /// <summary>One quick action from a card button.</summary>
    [RelayCommand]
    private Task RunOne(string key) => RunActions([.. QuickActions.Where(a => a.Key == key)]);

    private async Task RunActions(List<QuickAction> chosen)
    {
        if (!CanEdit || chosen.Count == 0)
        {
            Status = Loc.Get("NothingSelected");
            return;
        }
        if (chosen.Any(a => a.NeedsMap) && !HasMap)
        {
            var save = _save;
            await ScanMapCommand.ExecuteAsync(null);
            if (!HasMap || _save != save || !CanEdit) // the scan failed, was cancelled, or the save changed meanwhile
            {
                Status = MapStatus;
                return;
            }
        }
        var report = new List<string>();
        foreach (var action in chosen)
        {
            try
            {
                report.Add(action.Run());
            }
            catch (Exception e)
            {
                _changes.Add(Loc.Get("Error", action.Label)); // possibly half applied: keep it discardable
                report.Add($"{action.Label}: {Loc.Get("Error", e.Message)}");
            }
        }
        QuickReport = string.Join(Environment.NewLine, report);
        Status = chosen.Count == 1 ? report[0] : Loc.Get("QaDone");
        FillPages();
        Changed();
    }
}
