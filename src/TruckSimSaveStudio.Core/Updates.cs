using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TruckSimSaveStudio.Core;

/// <summary>A newer application release and the installer that carries it.</summary>
public sealed record AppRelease(Version Version, Uri Installer, string Sha256, long Size);

public static class Updates
{
    public const string Repository = "Deathgasm23/Save-Editor-ATS-ETS";
    public const string LatestApi = $"https://api.github.com/repos/{Repository}/releases/latest";
    public const string ReleasesPage = $"https://github.com/{Repository}/releases/latest";
    private const long MaxSize = 500L * 1024 * 1024;

    /// <summary>The newest game version this application was tried with.</summary>
    public static readonly Version TestedGame = new(1, 62);

    public static bool IsUntestedGame(string? fileVersion) =>
        ReadVersion(fileVersion) is { } v && new Version(v.Major, v.Minor) > TestedGame;

    /// <summary>
    /// The release described by GitHub's answer, or null if it is not newer than the running application.
    /// Only an installer from this repository with a published SHA-256 is accepted.
    /// </summary>
    public static AppRelease? Newer(string json, Version current)
    {
        using var document = JsonDocument.Parse(json);
        var release = document.RootElement;
        if (release.GetProperty("draft").GetBoolean() || release.GetProperty("prerelease").GetBoolean()
            || ReadVersion(release.GetProperty("tag_name").GetString()?.TrimStart('v', 'V')) is not { } version
            || version <= new Version(current.Major, current.Minor, Math.Max(current.Build, 0)))
            return null;

        var name = $"TruckSimSaveStudio-Setup-{version}.exe";
        foreach (var asset in release.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != name)
                continue;
            var url = asset.GetProperty("browser_download_url").GetString() ?? "";
            var digest = asset.TryGetProperty("digest", out var d) ? d.GetString() ?? "" : "";
            var size = asset.GetProperty("size").GetInt64();
            if (url.StartsWith($"https://github.com/{Repository}/releases/download/", StringComparison.Ordinal)
                && Regex.IsMatch(digest, @"^sha256:[0-9a-f]{64}\z") && size is > 0 and <= MaxSize)
                return new AppRelease(version, new Uri(url), digest["sha256:".Length..], size);
        }
        throw new InvalidDataException($"Version {version} has no installer that can be verified.");
    }

    /// <summary>Writes the download and checks it; a file that does not match is removed.</summary>
    public static async Task SaveVerified(Stream download, string path, AppRelease release)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long total = 0;
        await using (var file = File.Create(path))
        {
            var buffer = new byte[81920];
            int read;
            while ((read = await download.ReadAsync(buffer)) > 0 && (total += read) <= release.Size)
            {
                hash.AppendData(buffer, 0, read);
                await file.WriteAsync(buffer.AsMemory(0, read));
            }
        }
        if (total == release.Size && Convert.ToHexStringLower(hash.GetHashAndReset()) == release.Sha256)
            return;
        File.Delete(path);
        throw new InvalidDataException("The downloaded installer does not match the published one.");
    }

    // "1.62.3.3 (abc)" -> 1.62.3
    private static Version? ReadVersion(string? text) =>
        Regex.Match(text ?? "", @"^(\d{1,6})\.(\d{1,6})(?:\.(\d{1,6}))?") is { Success: true } m
            ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value),
                m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0)
            : null;
}
