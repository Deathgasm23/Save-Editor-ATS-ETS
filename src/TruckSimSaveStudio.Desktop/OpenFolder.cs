using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.Input;

namespace TruckSimSaveStudio.Desktop;

/// <summary>The folder button of the workspace bar.</summary>
public sealed partial class MainViewModel
{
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
