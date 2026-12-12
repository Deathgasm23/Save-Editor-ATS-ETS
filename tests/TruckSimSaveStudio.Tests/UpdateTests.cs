using System.Security.Cryptography;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Tests;

public class UpdateTests
{
    private const string Good = "https://github.com/Deathgasm23/Save-Editor-ATS-ETS/releases/download/v1.2.0/x.exe";
    private static readonly string Digest = "sha256:" + new string('a', 64);

    private static string Release(string tag, string url, string digest) => $$"""
        {"tag_name":"{{tag}}","draft":false,"prerelease":false,"assets":[
         {"name":"TruckSimSaveStudio-Setup-1.2.0.exe","browser_download_url":"{{url}}","digest":"{{digest}}","size":10}]}
        """;

    [Fact]
    public void Only_a_newer_release_with_a_verifiable_installer_is_offered()
    {
        Assert.Equal(new Version(1, 2, 0), Updates.Newer(Release("v1.2.0", Good, Digest), new Version(1, 1, 0, 0))!.Version);
        Assert.Null(Updates.Newer(Release("v1.2.0", Good, Digest), new Version(1, 2, 0, 0)));
        Assert.NotNull(Updates.Newer(Release("V1.2.0", Good, Digest), new Version(1, 1)));
        Assert.Throws<InvalidDataException>(() => Updates.Newer(Release("v1.2.0", "https://example.com/x.exe", Digest), new Version(1, 0)));
        Assert.Throws<InvalidDataException>(() => Updates.Newer(Release("v1.2.0", Good, ""), new Version(1, 0)));
    }

    [Fact]
    public async Task A_download_that_does_not_match_is_removed()
    {
        var path = Path.GetTempFileName();
        byte[] content = [1, 2, 3];
        var release = new AppRelease(new Version(1, 2), new Uri(Good), Convert.ToHexStringLower(SHA256.HashData(content)), 3);

        await Updates.SaveVerified(new MemoryStream(content), path, release);
        Assert.Equal(content, File.ReadAllBytes(path));

        await Assert.ThrowsAsync<InvalidDataException>(() => Updates.SaveVerified(new MemoryStream([1, 2, 4]), path, release));
        Assert.False(File.Exists(path));
    }

    [Theory]
    [InlineData("1.62.3.3 (abc)", false)]
    [InlineData("1.63.0.1", true)]
    [InlineData("2.0", true)]
    [InlineData("garbage", false)]
    public void Game_versions_newer_than_tested_are_noticed(string version, bool untested) =>
        Assert.Equal(untested, Updates.IsUntestedGame(version));
}
