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

    // A release found but not installed yet; the floating notice shows it until it is closed.
    [ObservableProperty, NotifyPropertyChangedFor(nameof(UpdateNotice))] private AppRelease? _available;
    private Version? _dismissed;

    public string UpdateNotice => Available is null ? "" : Loc.Get("UpdateTitle", Available.Version);

    /// <summary>The automatic checks only raise the notice; from Settings it also asks right away.</summary>
    public Task CheckForUpdate(bool asked) => Quietly(asked, async () =>
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var answer = await Web.GetAsync(Updates.LatestApi, timeout.Token);
        AppRelease? release = null;
        if (answer.StatusCode != System.Net.HttpStatusCode.NotFound) // 404: nothing released yet
        {
            answer.EnsureSuccessStatusCode();
            release = Updates.Newer(await answer.Content.ReadAsStringAsync(timeout.Token),
                typeof(MainViewModel).Assembly.GetName().Version!);
        }
        if (release is null)
        {
            if (asked)
                Status = Loc.Get("UpToDate");
            return;
        }
        if (asked || release.Version != _dismissed)
            Available = release;
        if (asked)
            await Offer(release);
    });

    private async Task Quietly(bool report, Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException or JsonException
            or OperationCanceledException or KeyNotFoundException or InvalidOperationException
            or System.ComponentModel.Win32Exception)
        {
            if (report)
                Status = Loc.Get("Error", e.Message);
        }
    }

    [RelayCommand]
    private Task InstallUpdate() => Available is { } release ? Quietly(true, () => Offer(release)) : Task.CompletedTask;

    [RelayCommand]
    private void DismissUpdate()
    {
        _dismissed = Available?.Version;
        Available = null;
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
