using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

// New application versions come from the GitHub releases; new game versions are only noticed.
public sealed partial class MainViewModel
{
    private static readonly HttpClient Web = new() { DefaultRequestHeaders = { { "User-Agent", "TruckSimSaveStudio" } } };

    // The installer leaves an uninstaller next to the application; the portable folder has none.
    private static bool Installed => File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));

    [ObservableProperty] private string _gameWarning = "";

    private void CheckGameVersion()
    {
        var exe = SelectedGame == Core.Profiles.Games[1] ? "amtrucks.exe" : "eurotrucks2.exe";
        var path = GameFolder(SelectedGame) is { } folder ? Path.Combine(folder, "bin", "win_x64", exe) : "";
        var version = File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).FileVersion : null;
        GameWarning = Updates.IsUntestedGame(version)
            ? Loc.Get("UntestedGame", SelectedGame, version!.Split(' ')[0], Updates.TestedGame)
            : "";
    }

    /// <summary>At start it stays silent unless there is a new version; from Settings it always answers.</summary>
    public async Task CheckForUpdate(bool asked)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var answer = await Web.GetAsync(Updates.LatestApi, timeout.Token);
            if (answer.StatusCode == System.Net.HttpStatusCode.NotFound) // nothing released yet
            {
                if (asked)
                    Status = Loc.Get("UpToDate");
                return;
            }
            answer.EnsureSuccessStatusCode();
            var release = Updates.Newer(await answer.Content.ReadAsStringAsync(timeout.Token),
                typeof(MainViewModel).Assembly.GetName().Version!);
            if (release is null)
            {
                if (asked)
                    Status = Loc.Get("UpToDate");
                return;
            }
            await Offer(release);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException or JsonException
            or OperationCanceledException or KeyNotFoundException or InvalidOperationException
            or System.ComponentModel.Win32Exception)
        {
            if (asked)
                Status = Loc.Get("Error", e.Message);
        }
    }

    private async Task Offer(AppRelease release)
    {
        if (!Installed)
        {
            if (Dialog.Ask(Loc.Get("UpdateTitle", release.Version), Loc.Get("UpdatePortable"), Loc.Get("OpenPage")))
                Process.Start(new ProcessStartInfo(Updates.ReleasesPage) { UseShellExecute = true });
            return;
        }
        if (IsDirty || IsBusy || IsScanning)
        {
            Status = Loc.Get("UpdateLater", release.Version);
            return;
        }
        if (!Dialog.Ask(Loc.Get("UpdateTitle", release.Version),
                Loc.Get("UpdateText", release.Size / 1024 / 1024), Loc.Get("UpdateNow")))
            return;

        var path = Path.Combine(Path.GetTempPath(), $"TruckSimSaveStudio-Setup-{release.Version}.exe");
        IsBusy = true; // locks the editor, so nothing is changed while the application is about to close
        Status = Loc.Get("Downloading");
        try
        {
            using var download = await Web.GetStreamAsync(release.Installer);
            await Updates.SaveVerified(download, path, release);
            Process.Start(path, "/SILENT /NORESTART");
            Application.Current.Shutdown();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task CheckUpdates() => CheckForUpdate(asked: true);
}
