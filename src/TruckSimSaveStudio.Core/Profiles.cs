using System.Text;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

public sealed record Profile(string Name, string Path, bool IsSteamCloud)
{
    /// <summary>The name with its folder, which tells profiles of the same name apart.</summary>
    public string Label => System.IO.Path.GetFileName(Path) is var folder && folder != Name ? $"{Name} ({folder})" : Name;

    public override string ToString() => Label;
}

public sealed record SaveSlot(string Name, string Path, DateTime Modified)
{
    public override string ToString() => Name;
}

public static class Profiles
{
    public static readonly string[] Games = ["Euro Truck Simulator 2", "American Truck Simulator"];

    public static string DocumentsFolder(string game) =>
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), game);

    public static IReadOnlyList<Profile> Find(string gameFolder) =>
    [
        .. from kind in new[] { "profiles", "steam_profiles" }
           let root = System.IO.Path.Combine(gameFolder, kind)
           where Directory.Exists(root)
           from dir in Directory.GetDirectories(root)
           select new Profile(DecodeName(System.IO.Path.GetFileName(dir)), dir, kind == "steam_profiles")
    ];

    public static IReadOnlyList<SaveSlot> Saves(Profile profile)
    {
        var root = System.IO.Path.Combine(profile.Path, "save");
        if (!Directory.Exists(root))
            return [];
        return
        [
            .. from dir in Directory.GetDirectories(root)
               let game = new FileInfo(System.IO.Path.Combine(dir, "game.sii"))
               where game.Exists && game.Length > 0
               orderby game.LastWriteTime descending
               select new SaveSlot(SaveName(dir), dir, game.LastWriteTime)
        ];
    }

    /// <summary>Profile folders are the UTF-8 name written as hex.</summary>
    public static string DecodeName(string folder)
    {
        try { return Encoding.UTF8.GetString(Convert.FromHexString(folder)); }
        catch (FormatException) { return folder; }
    }

    private static string SaveName(string dir)
    {
        var folder = System.IO.Path.GetFileName(dir);
        try
        {
            var info = SiiDocument.Parse(SiiFile.ReadText(File.ReadAllBytes(System.IO.Path.Combine(dir, "info.sii"))));
            var name = Unescape(info.Units.Single(u => u.Type == "save_container").Get("name") ?? "");
            return name.Length == 0 ? folder : $"{name} ({folder})";
        }
        catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or System.Security.Cryptography.CryptographicException)
        {
            return folder; // an unreadable info.sii must not hide the save
        }
    }

    /// <summary>Turns a quoted SII string with \xNN escapes back into readable text.</summary>
    public static string Unescape(string value)
    {
        if (value.Length < 2 || value[0] != '"')
            return value;
        var bytes = new List<byte>();
        for (var i = 1; i < value.Length - 1; i++)
        {
            if (value[i] == '\\' && i + 3 < value.Length && value[i + 1] == 'x')
            {
                bytes.Add(Convert.ToByte(value.Substring(i + 2, 2), 16));
                i += 3;
            }
            else
            {
                if (value[i] == '\\')
                    i++;
                bytes.Add((byte)value[i]);
            }
        }
        return Encoding.UTF8.GetString([.. bytes]);
    }
}
