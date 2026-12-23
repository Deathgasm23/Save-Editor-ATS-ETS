using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.SaveEngine;

public sealed record BackupInfo(DateTimeOffset Timestamp, string OriginalPath, string Sha256, string ChangeSummary);

/// <summary>A loaded save file. Every write is preceded by a backup; no backup, no write.</summary>
public sealed class SaveFile
{
    private string _hash;

    private SaveFile(string path, string hash, SiiDocument document) =>
        (FilePath, _hash, Document) = (path, hash, document);

    public string FilePath { get; }
    public SiiDocument Document { get; }

    public static bool IsGameRunning() =>
        Process.GetProcessesByName("eurotrucks2").Length + Process.GetProcessesByName("amtrucks").Length > 0;

    public static SaveFile Load(string path)
    {
        var data = File.ReadAllBytes(path);
        return new SaveFile(Path.GetFullPath(path), Hash(data), SiiDocument.Parse(SiiFile.ReadText(data)));
    }

    /// <summary>Writes the document as plain SII text and returns the backup folder.</summary>
    public string Save(string backupRoot, string changeSummary, Func<bool>? gameRunning = null)
    {
        if ((gameRunning ?? IsGameRunning)())
            throw new InvalidOperationException("Close the game before saving.");
        var original = File.ReadAllBytes(FilePath);
        if (Hash(original) != _hash)
            throw new InvalidOperationException("The file was changed by another program. Load it again.");

        var backup = Backup(FilePath, original, backupRoot, changeSummary);

        var text = Document.ToString();
        SiiDocument.Parse(text); // the result must still be a valid document
        var output = SiiFile.Encoding.GetBytes(text);
        if (SiiFile.Encoding.GetString(output) != text)
            throw new InvalidDataException("The text has characters that must be escaped as \\xNN.");

        Replace(FilePath, output, original);
        _hash = Hash(output);
        return backup;
    }

    /// <summary>Backups of one file, newest first.</summary>
    public static IReadOnlyList<(string Folder, BackupInfo Info)> Backups(string backupRoot, string path)
    {
        if (!Directory.Exists(backupRoot))
            return [];
        var found = new List<(string, BackupInfo)>();
        foreach (var folder in Directory.GetDirectories(backupRoot))
        {
            var json = Path.Combine(folder, "backup.json");
            try
            {
                if (File.Exists(json)
                    && JsonSerializer.Deserialize<BackupInfo>(File.ReadAllText(json)) is { } info
                    && string.Equals(info.OriginalPath, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                    found.Add((folder, info));
            }
            catch (JsonException) { } // a damaged entry must not hide the others
        }
        return [.. found.OrderByDescending(b => b.Item2.Timestamp)];
    }

    /// <summary>Puts a backup back. The current file is backed up first.</summary>
    public static void Restore(string backupFolder, string backupRoot, Func<bool>? gameRunning = null)
    {
        if ((gameRunning ?? IsGameRunning)())
            throw new InvalidOperationException("Close the game before restoring.");
        var info = JsonSerializer.Deserialize<BackupInfo>(File.ReadAllText(Path.Combine(backupFolder, "backup.json")))
            ?? throw new InvalidDataException("backup.json is empty.");
        var data = File.ReadAllBytes(Path.Combine(backupFolder, Path.GetFileName(info.OriginalPath)));
        if (Hash(data) != info.Sha256)
            throw new InvalidDataException("The backup is damaged.");

        var current = File.ReadAllBytes(info.OriginalPath);
        Backup(info.OriginalPath, current, backupRoot, "Before restore");
        Replace(info.OriginalPath, data, current);
    }

    internal static string Backup(string path, byte[] data, string root, string summary)
    {
        var now = DateTimeOffset.Now;
        var folder = Path.Combine(root, $"{now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("n")[..8]}");
        Directory.CreateDirectory(folder);
        var copy = Path.Combine(folder, Path.GetFileName(path));
        File.WriteAllBytes(copy, data);
        if (Hash(File.ReadAllBytes(copy)) != Hash(data))
            throw new IOException("The backup could not be verified.");
        File.WriteAllText(Path.Combine(folder, "backup.json"),
            JsonSerializer.Serialize(new BackupInfo(now, path, Hash(data), summary)));
        return folder;
    }

    internal static void Replace(string path, byte[] output, byte[] original)
    {
        var temp = path + ".tsss-tmp";
        try
        {
            File.WriteAllBytes(temp, output);
            if (Hash(File.ReadAllBytes(temp)) != Hash(output))
                throw new IOException("The temporary file does not match.");
            File.Move(temp, path, overwrite: true); // atomic on the same volume
            if (Hash(File.ReadAllBytes(path)) != Hash(output))
            {
                File.WriteAllBytes(path, original);
                throw new IOException("Verification failed, the original was put back.");
            }
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data));
}
