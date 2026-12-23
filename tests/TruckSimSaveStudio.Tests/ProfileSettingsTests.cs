using TruckSimSaveStudio.SaveEngine;

namespace TruckSimSaveStudio.Tests;

public sealed class ProfileSettingsTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("tsss-profiles").FullName;

    private string Profile(string name, string controls)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, name)).FullName;
        File.WriteAllText(Path.Combine(folder, "profile.sii"), "SiiNunit\n{\n}\n");
        File.WriteAllText(Path.Combine(folder, "controls.sii"), $"SiiNunit\n{{\ninput_config : .c {{\n a: {controls}\n}}\n}}\n");
        File.WriteAllText(Path.Combine(folder, "config.cfg"), controls);
        return folder;
    }

    private string Text(string folder, string file) => File.ReadAllText(Path.Combine(folder, file));

    [Fact]
    public void CopiesOnlyTheChosenFilesAfterBackingThemUp()
    {
        var (from, to) = (Profile("a", "1"), Profile("b", "2"));
        var backups = Path.Combine(_root, "backups");

        var copied = ProfileSettings.Copy(from, to, SettingsParts.Controls, backups, () => false);

        Assert.Equal(["controls.sii"], copied);
        Assert.Equal(Text(from, "controls.sii"), Text(to, "controls.sii"));
        Assert.Equal("2", Text(to, "config.cfg"));
        var backup = Assert.Single(Directory.GetDirectories(backups));
        Assert.Contains("a: 2", File.ReadAllText(Path.Combine(backup, "controls.sii")));
    }

    [Fact]
    public void AFailureLeavesTheTargetAsItWas()
    {
        var (from, to) = (Profile("a", "1"), Profile("b", "2"));
        var locked = Path.Combine(to, "config.cfg");
        File.SetAttributes(locked, FileAttributes.ReadOnly); // the second file cannot be replaced
        var before = Text(to, "controls.sii");
        try
        {
            Assert.ThrowsAny<Exception>(() => ProfileSettings.Copy(from, to,
                SettingsParts.Controls | SettingsParts.Game, Path.Combine(_root, "backups"), () => false));
            Assert.Equal(before, Text(to, "controls.sii"));
        }
        finally
        {
            File.SetAttributes(locked, FileAttributes.Normal);
        }
    }

    [Fact]
    public void RefusesWhileTheGameRuns() =>
        Assert.Throws<InvalidOperationException>(() => ProfileSettings.Copy(
            Profile("a", "1"), Profile("b", "2"), SettingsParts.Controls, Path.Combine(_root, "backups"), () => true));

    public void Dispose() => Directory.Delete(_root, true);
}
