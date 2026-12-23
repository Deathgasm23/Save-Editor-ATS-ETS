using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.Input;

namespace TruckSimSaveStudio.Desktop;

/// <summary>The orange bar on the left and the folder button.</summary>
public sealed partial class MainViewModel
{
    /// <summary>
    /// Runs the action on what is ticked in the matching list. With nothing ticked it opens that list instead,
    /// so a button here never changes everything by surprise.
    /// </summary>
    [RelayCommand]
    private void QuickBar(string key)
    {
        if (key == "Discover")
        {
            Page = 5; // map discovery, where the categories are chosen
            return;
        }
        var (list, page) = key switch
        {
            "Visit" => (CitiesPage, 6),
            "Buy" or "MaxUpgrade" => (GaragesPage, 7),
            "Repair" when Page == 11 => (TrailersPage, 11),
            _ => (TrucksPage, 10),
        };
        if (Pages[list].CheckedIds.Count == 0)
        {
            Page = page;
            Status = Loc.Get("SelectFirst");
            return;
        }
        Pages[list].Actions.First(a => a.Label == Loc.Get(key)).Command.Execute(null);
    }

    [RelayCommand]
    private void OpenFolder()
    {
        var folder = Core.Profiles.DocumentsFolder(SelectedGame);
        if (Directory.Exists(folder))
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        else
            Status = Loc.Get("GameNotFound", SelectedGame);
    }
}
