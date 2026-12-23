using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

/// <summary>Explorable map items come from the installed game, read by the separate scanner program.</summary>
public sealed partial class MainViewModel
{
    private static readonly string MapCache = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TruckSimSaveStudio", "MapCache");

    private MapData? _map;
    private string _mapGame = "";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsWorking))] private bool _isScanning;
    [ObservableProperty] private string _mapStatus = "";

    public bool HasMap => _map is not null && _mapGame == SelectedGame;

    public bool IsWorking => IsBusy || IsScanning;

    private static Process? _scanner;

    /// <summary>The scanner must not outlive the window: it holds gigabytes and the installer needs its files.</summary>
    public static void StopScanner()
    {
        try { _scanner?.Kill(); }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { } // already gone
    }

    private static string? GameFolder(string game)
    {
        if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is not string steam)
            return null;
        var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        var libraries = File.Exists(vdf) ? GameMap.SteamLibraries(File.ReadAllText(vdf)) : [];
        return libraries.Prepend(Path.GetFullPath(steam))
            .Select(l => Path.Combine(l, "steamapps", "common", game))
            .FirstOrDefault(Directory.Exists);
    }

    /// <summary>Changes whenever an archive is added, removed or updated, so an old scan is not reused.</summary>
    private static string Fingerprint(string folder)
    {
        var listing = string.Join('|', new DirectoryInfo(folder).GetFiles("*.scs").OrderBy(f => f.Name, StringComparer.Ordinal)
            .Select(f => $"{f.Name}:{f.Length}:{f.LastWriteTimeUtc.Ticks}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(listing)))[..16];
    }

    private async Task LoadMap(bool rebuild, CancellationToken cancel, bool cachedOnly = false)
    {
        if (IsScanning)
            return; // one scan at a time
        var game = SelectedGame;
        var folder = GameFolder(game) ?? throw new DirectoryNotFoundException(Loc.Get("GameNotFound", game));
        var ats = game == Core.Profiles.Games[1];
        var cache = Path.Combine(MapCache, $"{(ats ? "ats" : "ets2")}-{Fingerprint(folder)}-i.txt"); // "-i": scans with pictures
        var prefix = ats ? "ats" : "ets2";
        // A scan of an older game version means the game was updated since: scan again without being asked.
        if (cachedOnly && !File.Exists(cache) && !(Directory.Exists(MapCache) && Directory.EnumerateFiles(MapCache, $"{prefix}-*.txt").Any()))
            return;
        IsScanning = true;
        try
        {
            if (rebuild || !File.Exists(cache))
            {
                MapStatus = Loc.Get("Scanning", folder);
                Status = Loc.Get("ScanBackground");
                RefreshTeleport();
                Directory.CreateDirectory(MapCache);
                await RunScanner(folder, ats ? "/map/usa.mbd" : "/map/europe.mbd", cache, cancel);
                Status = Loc.Get("ScanDone");
            }
            var lines = await File.ReadAllLinesAsync(cache, cancel);
            _map = await Task.Run(() => MapData.Parse(lines), cancel);
            _mapGame = game;
            UseIcons(cache + ".icons");
            MapStatus = Loc.Get("MapReady", _map.Items.Count, File.GetLastWriteTime(cache));
        }
        finally
        {
            IsScanning = false;
            FillPages();
        }
        if (game != SelectedGame)
            await LoadCachedMap(); // the other game was opened while this one was being scanned
    }

    private static async Task RunScanner(string folder, string map, string output, CancellationToken cancel)
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "scanner", "TruckSimSaveStudio.MapScanner.exe");
        if (!File.Exists(exe))
            throw new FileNotFoundException(Loc.Get("ScannerMissing"), exe);
        var start = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true,
        };
        foreach (var argument in new[] { folder, map, output })
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        _scanner = process;
        try
        {
            var text = process.StandardOutput.ReadToEndAsync(cancel);
            var error = process.StandardError.ReadToEndAsync(cancel);
            await process.WaitForExitAsync(cancel);
            await text;
            if (process.ExitCode != 0)
                throw new InvalidDataException((await error).Trim());
        }
        finally
        {
            if (!process.HasExited)
                process.Kill();
            _scanner = null;
        }
    }

    [RelayCommand(IncludeCancelCommand = true)]
    private Task ScanMap(CancellationToken cancel) => TryScan(false, cancel);

    [RelayCommand(IncludeCancelCommand = true)]
    private Task RebuildMap(CancellationToken cancel) => TryScan(true, cancel);

    private async Task TryScan(bool rebuild, CancellationToken cancel)
    {
        try
        {
            await LoadMap(rebuild, cancel);
        }
        catch (OperationCanceledException)
        {
            MapStatus = Loc.Get("Cancelled");
        }
        catch (Exception e)
        {
            MapStatus = Loc.Get("Error", e.Message);
        }
    }

    /// <summary>Reads the scan made earlier, or makes a new one if the game changed since.</summary>
    private async Task LoadCachedMap()
    {
        if (HasMap)
            return;
        try
        {
            await LoadMap(false, CancellationToken.None, cachedOnly: true);
        }
        catch (Exception e)
        {
            MapStatus = Loc.Get("Error", e.Message); // a damaged cache is fixed with "Rebuild map cache"
        }
    }
}