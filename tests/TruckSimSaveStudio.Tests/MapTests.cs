using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public sealed class MapTests
{
    private const string Sample =
        "SiiNunit\n{\neconomy : e {\n discovered_items: 1\n discovered_items[0]: 7\n other: 1\n}\n}\n";

    [Fact]
    public void Discovering_adds_new_items_and_keeps_the_old_ones()
    {
        var document = SiiDocument.Parse(Sample);
        Assert.Equal(new BulkResult(3, 2, 1, 0), GameMap.Discover(document, ["9", "7", "8"]));
        Assert.Equal(["7", "9", "8"], document.Find("e")!.GetArray("discovered_items"));
        Assert.Equal("1", document.Find("e")!.Get("other"));
        Assert.Throws<InvalidDataException>(() => GameMap.Discover(document, ["1\n"  + "x: 1"]));
    }

    [Fact]
    public void A_very_large_map_is_written_quickly()
    {
        var document = SiiDocument.Parse(Sample);
        var ids = Enumerable.Range(100, 300_000).Select(i => i.ToString()).ToList();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        GameMap.Discover(document, ids);
        GameMap.Discover(document, ["1"]); // rewrites the large list
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), clock.Elapsed.ToString());
        Assert.Equal(300_002, document.Find("e")!.GetArray("discovered_items").Count);
    }

    [Fact]
    public void Steam_libraries_are_read_from_the_vdf() =>
        Assert.Equal([@"C:\Steam", @"D:\Program File\Steam"], GameMap.SteamLibraries(
            "\"libraryfolders\"\n{\n \"0\" { \"path\"  \"C:\\\\Steam\" }\n \"1\" { \"path\"\t\"D:\\\\Program File\\\\Steam\" }\n}"));
}
