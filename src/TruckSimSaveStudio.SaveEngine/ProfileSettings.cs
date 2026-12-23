using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.SaveEngine;

[Flags]
public enum SettingsParts { None = 0, Controls = 1, Game = 2, Shifter = 4 }

/// <summary>Copies settings files from one profile folder into another, byte for byte.</summary>
public static class ProfileSettings
{
    private const int MaxBytes = 5 * 1024 * 1024; // the real files are a few dozen KB

    public static IReadOnlyList<string> Files(string profile, SettingsParts parts)
    {
        List<string> patterns = [];
        if (parts.HasFlag(SettingsParts.Controls))
            patterns.Add("controls.sii");
        if (parts.HasFlag(SettingsParts.Game))
            patterns.AddRange(["config.cfg", "config_local.cfg"]);
        if (parts.HasFlag(SettingsParts.Shifter))
            patterns.Add("gearbox_layout_*.sii");
        return [.. patterns.SelectMany(p => Directory.GetFiles(profile, p)).Select(f => Path.GetFileName(f)!)];
    }

    /// <summary>
    /// Every source file is checked before anything changes, every file to be replaced is backed up, and a
    /// failure puts the target back as it was. Returns the names of the copied files.
    /// </summary>
    public static IReadOnlyList<string> Copy(string source, string target, SettingsParts parts, string backupRoot,
        Func<bool>? gameRunning = null)
    {
        if ((gameRunning ?? SaveFile.IsGameRunning)())
            throw new InvalidOperationException("Close the game before copying settings.");
        if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose two different profiles.");
        if (!File.Exists(Path.Combine(target, "profile.sii")))
            throw new InvalidOperationException("The target is not a profile folder.");

        var files = Files(source, parts).Select(name => (Name: name, Data: Read(Path.Combine(source, name)))).ToList();
        if (files.Count == 0)
            throw new InvalidOperationException("The source profile has none of the chosen files.");

        var originals = new List<(string Path, byte[]? Data)>();
        foreach (var (name, _) in files)
        {
            var path = Path.GetFullPath(Path.Combine(target, name));
            var old = File.Exists(path) ? File.ReadAllBytes(path) : null;
            if (old is not null)
                SaveFile.Backup(path, old, backupRoot, "Before copying settings");
            originals.Add((path, old));
        }

        var written = 0;
        try
        {
            for (; written < files.Count; written++)
                SaveFile.Replace(originals[written].Path, files[written].Data, originals[written].Data ?? []);
        }
        catch
        {
            foreach (var (path, data) in originals.Take(written))
            {
                if (data is null)
                    File.Delete(path);
                else
                    File.WriteAllBytes(path, data);
            }
            throw;
        }
        return [.. files.Select(f => f.Name)];
    }

    private static byte[] Read(string path)
    {
        var length = new FileInfo(path).Length;
        if (length is 0 or > MaxBytes)
            throw new InvalidDataException($"{Path.GetFileName(path)} has an unexpected size.");
        var data = File.ReadAllBytes(path);
        if (path.EndsWith(".sii", StringComparison.OrdinalIgnoreCase))
            SiiDocument.Parse(SiiFile.ReadText(data)); // a damaged file must not spread
        return data;
    }
}
