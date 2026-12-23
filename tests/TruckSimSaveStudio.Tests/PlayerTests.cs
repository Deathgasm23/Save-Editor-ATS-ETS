using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public sealed class PlayerTests
{
    private const string Sample =
        "SiiNunit\n{\nbank : b {\n money_account: 10\n}\neconomy : e {\n experience_points: 5\n adr: 0\n long_dist: 0\n" +
        " heavy: 0\n fragile: 0\n urgent: 0\n mechanical: 0\n}\n}\n";

    [Fact]
    public void Player_values_are_written_and_read_back()
    {
        var document = SiiDocument.Parse(Sample);
        var data = new PlayerData(1_000_000, 500, 63, 6, 5, 4, 3, 2);

        data.WriteTo(document);

        Assert.Equal(data, PlayerData.Read(SiiDocument.Parse(document.ToString())));
    }

    [Fact]
    public void Out_of_range_values_change_nothing()
    {
        var document = SiiDocument.Parse(Sample);
        var data = PlayerData.Read(document) with { Money = 99, Eco = 7 };

        Assert.Throws<ArgumentOutOfRangeException>(() => data.WriteTo(document));
        Assert.Equal(Sample, document.ToString());
    }

    [Fact]
    public void Names_are_decoded()
    {
        Assert.Equal("Test", Profiles.DecodeName("54657374"));
        Assert.Equal("Test (54657374)", new Profile("Test", System.IO.Path.Combine("profiles", "54657374"), false).Label);
        Assert.Equal("Ș 1", Profiles.Unescape("\"\\xc8\\x98 1\""));
    }
}
