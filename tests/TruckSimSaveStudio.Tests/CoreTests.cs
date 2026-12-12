using System.IO.Compression;
using System.Security.Cryptography;
using TruckSimSaveStudio.SaveEngine;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public sealed class CoreTests : IDisposable
{
    private const string Sample =
        "SiiNunit\r\n{\r\nbank : _nameless.1.0001 {\r\n money_account: 1000\r\n unknown_mod_field: &3f800000\r\n}\r\n\r\n" +
        "economy : _nameless.1.0002 {\r\n visited_cities: 1\r\n visited_cities[0]: berlin\r\n experience_points: 5\r\n}\r\n\r\n}\r\n";

    private readonly string _dir = Directory.CreateTempSubdirectory("tsss").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string WriteSample()
    {
        var path = Path.Combine(_dir, "game.sii");
        File.WriteAllText(path, Sample);
        return path;
    }

    private string Backups => Path.Combine(_dir, "backups");

    [Fact]
    public void Unchanged_document_is_identical() => Assert.Equal(Sample, SiiDocument.Parse(Sample).ToString());

    [Fact]
    public void Edits_touch_only_their_lines()
    {
        var document = SiiDocument.Parse(Sample);
        document.Find("_nameless.1.0001")!.Set("money_account", "5000000");
        document.Find("_nameless.1.0002")!.SetArray("visited_cities", ["berlin", "praha"]);

        Assert.Equal(
            Sample.Replace("money_account: 1000", "money_account: 5000000")
                  .Replace("visited_cities: 1", "visited_cities: 2")
                  .Replace("berlin\r\n", "berlin\r\n visited_cities[1]: praha\r\n"),
            document.ToString());
        Assert.Throws<KeyNotFoundException>(() => document.Find("_nameless.1.0001")!.Set("invented", "1"));
    }

    [Theory]
    [InlineData("SiiNunit\n{\na : x {\n}\na : x {\n}\n}")]
    [InlineData("SiiNunit\n{\na : x {\n f: 1\n")]
    [InlineData("SiiNunit\n{\na : x {\n f[0]: 1\n \"\"\n}\n}")] // value that lost its "name:" prefix
    public void Broken_documents_are_rejected(string text) =>
        Assert.Throws<InvalidDataException>(() => SiiDocument.Parse(text));

    [Fact]
    public void Binary_file_decodes_to_text()
    {
        var b = new MemoryStream();
        var w = new BinaryWriter(b);
        void Str(string s) { w.Write((uint)s.Length); w.Write(SiiFile.Encoding.GetBytes(s)); }
        w.Write("BSII"u8); w.Write(3u);
        w.Write(0u); w.Write((byte)1); w.Write(7u); Str("bank");
        w.Write(0x31u); Str("money_account");
        w.Write(0x06u); Str("values");
        w.Write(0x01u); Str("name");
        w.Write(0u);
        w.Write(7u); w.Write((byte)0xff); w.Write(0x0193_0d37_d088UL);
        w.Write(-5L);
        w.Write(2u); w.Write(2f); w.Write(0.5f);
        Str("a b");
        w.Write(0u); w.Write((byte)0);

        Assert.Equal(
            "SiiNunit\n{\nbank : _nameless.193.0d37.d088 {\n money_account: -5\n values: 2\n" +
            " values[0]: 2\n values[1]: &3f000000\n name: \"a b\"\n}\n\n}\n",
            SiiFile.ReadText(b.ToArray()));
        Assert.ThrowsAny<IOException>(() => SiiFile.ReadText(b.ToArray()[..^3]));
    }

    [Fact]
    public void Save_backs_up_and_can_be_restored()
    {
        var path = WriteSample();
        var save = SaveFile.Load(path);
        save.Document.Find("_nameless.1.0001")!.Set("money_account", "42");

        var backup = save.Save(Backups, "money", () => false);

        Assert.Contains("money_account: 42", File.ReadAllText(path));
        Assert.Equal(Sample, File.ReadAllText(Path.Combine(backup, "game.sii")));
        Assert.Equal(backup, SaveFile.Backups(Backups, path).Single().Folder);
        SaveFile.Restore(backup, Backups, () => false);
        Assert.Equal(Sample, File.ReadAllText(path));
        Assert.Equal(2, Directory.GetDirectories(Backups).Length);
    }

    [Fact]
    public void Save_refuses_when_unsafe()
    {
        var path = WriteSample();
        var save = SaveFile.Load(path);

        Assert.Throws<InvalidOperationException>(() => save.Save(Backups, "x", () => true));
        File.WriteAllText(Path.Combine(_dir, "blocker"), "");
        Assert.ThrowsAny<IOException>(() => save.Save(Path.Combine(_dir, "blocker"), "x", () => false));
        Assert.Equal(Sample, File.ReadAllText(path));
        File.AppendAllText(path, " ");
        Assert.Throws<InvalidOperationException>(() => save.Save(Backups, "x", () => false));
    }

    /// <summary>Runs only when TSSS_SAVES points to a game Documents folder. Works on in-memory copies.</summary>
    [RealSavesFact]
    public void Every_real_save_decodes_and_round_trips()
    {
        var root = Environment.GetEnvironmentVariable("TSSS_SAVES")!;
        var failures = new List<string>();
        var checkedFiles = 0;
        foreach (var path in Directory.EnumerateFiles(root, "*.sii", SearchOption.AllDirectories)
                     .Where(p => Path.GetFileName(p) is "game.sii" or "info.sii" or "profile.sii"))
        {
            var data = File.ReadAllBytes(path);
            if (data.Length == 0) continue;
            try
            {
                var text = SiiFile.ReadText(data);
                var document = SiiDocument.Parse(text);
                Assert.Equal(text, document.ToString());
                if (Path.GetFileName(path) == "game.sii")
                {
                    var bank = document.Units.Single(u => u.Type == "bank");
                    Assert.True(long.TryParse(bank.Get("money_account"), out _));
                    var economy = document.Units.Single(u => u.Type == "economy");
                    Assert.True(uint.TryParse(economy.Get("experience_points"), out _));
                    Assert.Empty(MissingReferences(document));
                }
                checkedFiles++;
            }
            catch (Exception e)
            {
                failures.Add($"{Path.GetRelativePath(root, path)}: {e.Message}");
            }
        }
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(checkedFiles > 0);
    }

    private static IEnumerable<string> MissingReferences(SiiDocument document) =>
        System.Text.RegularExpressions.Regex.Matches(document.ToString(), @": (_nameless\.[0-9a-f.]+)\r?$",
                System.Text.RegularExpressions.RegexOptions.Multiline)
            .Select(m => m.Groups[1].Value).Where(id => document.Find(id) is null).Distinct().Take(5);
}

public sealed class RealSavesFactAttribute : FactAttribute
{
    public RealSavesFactAttribute()
    {
        if (!Directory.Exists(Environment.GetEnvironmentVariable("TSSS_SAVES")))
            Skip = "Set TSSS_SAVES to run against real saves.";
    }
}
