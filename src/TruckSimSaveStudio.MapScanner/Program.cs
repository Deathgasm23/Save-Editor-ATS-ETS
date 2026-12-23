// GPL v2 (see LICENSE): this program links TruckLib. The editor only runs it and reads the file it writes.
using System.Numerics;
using System.Text.RegularExpressions;
using TruckLib.HashFs;
using TruckLib.ScsMap;

if (args.Length != 3)
{
    Console.Error.WriteLine("usage: <game folder> <map, e.g. /map/europe.mbd> <output file>");
    return 2;
}

try
{
    var readers = Archives(args[0]);
    var files = new AssetLoader(readers.ToArray());
    var map = Map.Open(args[1], files);

    // What the game itself marks as explored: items drawn on the map that are not secret roads.
    var lines = map.MapItems.Values
        .Where(item => item switch
        {
            Road road => road.ShowInUiMap && !road.Secret && road.Collision,
            Prefab prefab => prefab.ShowInUiMap && !prefab.Secret,
            MapArea area => !area.Secret,
            _ => false,
        })
        .Select(item => $"I {item.Uid} {item.GetType().Name}")
        .Order(StringComparer.Ordinal)
        .ToList();
    if (lines.Count == 0)
        throw new InvalidDataException("No discoverable items were found.");

    // Each definition unit is "<type> : <name> { ... }"; every DLC adds its own files.
    IEnumerable<(string Name, string Body)> Units(string folder, string prefix, string type) =>
        !files.DirectoryExists(folder) ? [] : files.GetFiles(folder)
            .Select(f => f.StartsWith('/') ? f : $"{folder}/{f}")
            .Where(f => Path.GetFileName(f).StartsWith(prefix, StringComparison.Ordinal) && files.FileExists(f))
            .SelectMany(f => Regex.Matches(files.ReadAllText(f), $@"{type}\s*:\s*(\S+)\s*\{{(.*?)\}}", RegexOptions.Singleline))
            .Select(m => (m.Groups[1].Value, m.Groups[2].Value));

    static string Field(string body, string name) =>
        Regex.Match(body, $@"(?m)^\s*{name}:\s*""?([^""\r\n]*)").Groups[1].Value.Trim();

    var brands = Units("/def/world", "prefab", "prefab_model")
        .GroupBy(u => u.Name["prefab.".Length..])
        .ToDictionary(g => g.Key, g => Regex.Match(Field(g.First().Body, "model_desc"), @"/truck_dealer/([a-z0-9_]+)/").Groups[1].Value);

    var cityAreas = map.MapItems.Values.OfType<CityArea>().Where(c => c.Node is not null).ToList();
    string CityAt(Vector3 at) => cityAreas.MinBy(c => Vector2.DistanceSquared(
        new Vector2(c.Node.Position.X, c.Node.Position.Z), new Vector2(at.X, at.Z)))!.Name.ToString();

    // Truck dealers and recruitment agencies are service points; the save knows them by the city they stand in.
    lines.AddRange(map.MapItems.Values.OfType<Service>()
        .Where(s => s.ServiceType is ServiceType.TruckDealer or ServiceType.Recruitment && s.Node is not null)
        .Select(s =>
        {
            var model = (s.Prefab as Prefab)?.Model.ToString() ?? "";
            var brand = s.ServiceType == ServiceType.TruckDealer && brands.GetValueOrDefault(model) is { Length: > 0 } b ? b : "-";
            return $"{(s.ServiceType == ServiceType.TruckDealer ? 'D' : 'A')} {CityAt(s.Node.Position)} {brand}";
        })
        .Distinct()
        .Order(StringComparer.Ordinal));

    // One service station per city, the nearest to it, with the heading its node has: that is where a truck can stand.
    string F(float value) => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
    lines.AddRange(map.MapItems.Values.OfType<Service>()
        .Where(s => s.ServiceType == ServiceType.ServiceStation && s.Node is not null)
        .GroupBy(s => CityAt(s.Node.Position))
        .Select(g =>
        {
            var city = cityAreas.First(c => c.Name.ToString() == g.Key).Node.Position;
            var node = g.MinBy(s => Vector3.DistanceSquared(s.Node.Position, city))!.Node;
            var (p, q) = (node.Position, node.Rotation);
            return $"S {g.Key} {F(p.X)} {F(p.Y)} {F(p.Z)} {F(q.W)} {F(q.X)} {F(q.Y)} {F(q.Z)}";
        })
        .Order(StringComparer.Ordinal));

    lines.AddRange(Units("/def", "city", "city_data").Concat(Units("/def/city", "", "city_data"))
        .Where(u => u.Name.StartsWith("city.", StringComparison.Ordinal))
        .Select(u => $"C {u.Name["city.".Length..]} {Field(u.Body, "country")} {Field(u.Body, "city_name")}")
        .Distinct()
        .Order(StringComparer.Ordinal));

    // The roads the game draws on its own map, as straight pieces: enough for an overview of a whole continent.
    lines.AddRange(map.MapItems.Values.OfType<Road>()
        .Where(r => r.ShowInUiMap && !r.Secret && r.Node is not null && r.ForwardNode is not null)
        .Select(r => (A: r.Node.Position, B: ((Node)r.ForwardNode).Position))
        .Select(r => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"R {r.A.X:F0} {r.A.Z:F0} {r.B.X:F0} {r.B.Z:F0}")));

    // The faces of the drivers, for the lists.
    var icons = Directory.CreateDirectory(args[2] + ".icons").FullName;
    IEnumerable<string> Listed(string folder) => readers.Where(r => r.DirectoryExists(folder))
        .SelectMany(r => r.GetDirectoryListing(folder).Files)
        .Select(p => p.StartsWith('/') ? p.TrimEnd('/') : $"{folder}/{p.TrimEnd('/')}").Distinct();

    void Picture(string tobj, string name, int shrink)
    {
        var reader = readers.FirstOrDefault(r => r.FileExists(tobj));
        var dds = reader?.Extract(tobj).FirstOrDefault(p => p.Length > 148 && p[0] == 'D' && p[1] == 'D' && p[2] == 'S');
        if (dds is null || Pixels(dds, shrink) is not { } picture)
            return;
        File.WriteAllBytes(Path.Combine(icons, name), picture);
    }

    // Driver N of the save has picture N; 64 pixels are enough for a list.
    foreach (var tobj in Listed("/material/ui/driver").Where(f => f.EndsWith(".tobj", StringComparison.Ordinal)))
        if (int.TryParse(Path.GetFileNameWithoutExtension(tobj), out var number))
            try { Picture(tobj, $"driver.{number}", 4); }
            catch (Exception e) { Console.Error.WriteLine($"{tobj}: {e.Message}"); }

    File.WriteAllLines(args[2] + ".tmp", lines);
    File.Move(args[2] + ".tmp", args[2], overwrite: true);
    Console.WriteLine(lines.Count);
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

// A 32-bit DDS as width, height and BGRA pixels, shrunk by whole steps. Compressed textures are left out.
static byte[]? Pixels(byte[] dds, int shrink)
{
    int Int(int at) => BitConverter.ToInt32(dds, at);
    var dx10 = Int(84) == 0x30315844; // "DX10"
    bool rgba;
    if (dx10 && Int(128) is 87 or 91)
        rgba = false;
    else if (dx10 && Int(128) is 28 or 29)
        rgba = true;
    else if (Int(84) == 0 && Int(88) == 32)
        rgba = Int(92) == 0xFF;
    else
        return null;
    var (height, width, start) = (Int(12), Int(16), dx10 ? 148 : 128);
    if (width is <= 0 or > 1024 || height is <= 0 or > 1024 || dds.Length < start + width * height * 4)
        return null;
    var (w, h) = (width / shrink, height / shrink);
    var result = new byte[8 + w * h * 4];
    BitConverter.TryWriteBytes(result.AsSpan(0), w);
    BitConverter.TryWriteBytes(result.AsSpan(4), h);
    for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
            for (var c = 0; c < 4; c++)
            {
                var sum = 0;
                for (var dy = 0; dy < shrink; dy++)
                    for (var dx = 0; dx < shrink; dx++)
                        sum += dds[start + ((y * shrink + dy) * width + x * shrink + dx) * 4 + c];
                var channel = rgba && c != 3 ? 2 - c : c;
                result[8 + (y * w + x) * 4 + channel] = (byte)(sum / (shrink * shrink));
            }
    return result;
}

// DLC archives come first so their sectors win over the base game's.
static IHashFsReader[] Archives(string game) => Directory.GetFiles(game, "*.scs")
    .OrderByDescending(p => Path.GetFileName(p).StartsWith("dlc_", StringComparison.Ordinal))
    .ThenBy(p => p, StringComparer.Ordinal)
    .Select(p => (IHashFsReader)HashFsReader.Open(p))
    .ToArray();
