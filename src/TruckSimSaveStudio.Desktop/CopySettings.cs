using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SaveEngine;

namespace TruckSimSaveStudio.Desktop;

/// <summary>Controls, game settings and shifter layouts from one profile to another.</summary>
public sealed partial class MainViewModel
{
    [ObservableProperty] private Profile? _copyFrom;
    [ObservableProperty] private Profile? _copyTo;
    [ObservableProperty] private bool _copyControls = true;
    [ObservableProperty] private bool _copyGame;
    [ObservableProperty] private bool _copyShifter;

    // Steam Cloud profiles are read-only here, as everywhere in the editor: the cloud would undo the copy.
    public IReadOnlyList<Profile> LocalProfiles => [.. ProfileList.Where(p => !p.IsSteamCloud)];

    [RelayCommand]
    private void CopyProfileSettings()
    {
        var parts = (CopyControls ? SettingsParts.Controls : 0) | (CopyGame ? SettingsParts.Game : 0)
                    | (CopyShifter ? SettingsParts.Shifter : 0);
        if (CopyFrom is not { } from || CopyTo is not { } to || parts == 0)
        {
            Status = Loc.Get("CopyChoose");
            return;
        }
        if (!Confirm("CopyConfirm", from.Label, to.Label))
            return;
        try
        {
            var files = ProfileSettings.Copy(from.Path, to.Path, parts, BackupRoot);
            Status = Loc.Get("CopyDone", files.Count, to.Label);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException
            or InvalidOperationException or System.Security.Cryptography.CryptographicException)
        {
            Status = Loc.Get("Error", e.Message);
        }
    }

    [RelayCommand]
    private void OpenBackups()
    {
        Directory.CreateDirectory(BackupRoot);
        Process.Start(new ProcessStartInfo(BackupRoot) { UseShellExecute = true });
    }
}
