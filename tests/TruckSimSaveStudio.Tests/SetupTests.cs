using TruckSimSaveStudio.Setup;

namespace TruckSimSaveStudio.Tests;

public class SetupTests
{
    [Fact]
    public void The_update_started_by_the_application_shows_no_window()
    {
        Assert.True(SetupLogic.IsSilent(["/SILENT", "/NORESTART"]));
        Assert.True(SetupLogic.IsSilent(["/verysilent"]));
        Assert.False(SetupLogic.IsSilent(["/DIR=C:\\x"]));
    }

    [Fact]
    public void Folders_with_spaces_reach_the_engine_whole()
    {
        var line = SetupLogic.InstallArguments(@"C:\My Apps\Save Studio", false, @"C:\t\p.txt", @"C:\t\log.txt");

        Assert.Contains("\"/DIR=C:\\My Apps\\Save Studio\"", line);
        Assert.Contains("/TASKS= ", line);
        Assert.Contains("/LAUNCH=no", line);
        Assert.Equal(@"C:\a b", SetupLogic.Option(["/dir=C:\\a b"], "DIR"));
    }
}
