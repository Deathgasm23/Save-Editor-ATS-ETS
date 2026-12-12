using System.Globalization;
using System.Text;

namespace TruckSimSaveStudio.SiiParser;

/// <summary>Binary SII (versions 2 and 3) to text. Unknown value types stop the decode: guessing would lose data.</summary>
internal static class Bsii
{
    private const string Alphabet = "0123456789abcdefghijklmnopqrstuvwxyz_";

    private sealed record Field(uint Type, string Name, Dictionary<uint, string>? Ordinals);
    private sealed record Structure(string Name, List<Field> Fields);

    public static string ToText(byte[] data)
    {
        var r = new BinaryReader(new MemoryStream(data));
        r.ReadUInt32(); // signature
        var version = r.ReadUInt32();
        if (version is not (2 or 3))
            throw new InvalidDataException($"BSII version {version} is not supported.");

        var structures = new Dictionary<uint, Structure>();
        var text = new StringBuilder("SiiNunit\n{\n");
        while (true)
        {
            var blockType = r.ReadUInt32();
            if (blockType == 0)
            {
                if (r.ReadByte() == 0)
                    break;
                var id = r.ReadUInt32();
                var structure = new Structure(String(r), []);
                for (var type = r.ReadUInt32(); type != 0; type = r.ReadUInt32())
                {
                    var name = String(r);
                    structure.Fields.Add(new Field(type, name, type == 0x37 ? Ordinals(r) : null));
                }
                structures[id] = structure;
                continue;
            }

            if (!structures.TryGetValue(blockType, out var s))
                throw new InvalidDataException($"Data block uses undefined structure {blockType}.");
            text.Append(s.Name).Append(" : ").Append(Id(r)).Append(" {\n");
            foreach (var field in s.Fields)
                WriteField(text, r, field);
            text.Append("}\n\n");
        }

        if (r.BaseStream.Position != data.Length)
            throw new InvalidDataException("Unexpected data after the end of the BSII stream.");
        return text.Append("}\n").ToString();
    }

    private static void WriteField(StringBuilder text, BinaryReader r, Field field)
    {
        // Array types are the scalar type + 1, except 0x36 (bool), which follows the same rule.
        Func<BinaryReader, string>? scalar = Scalar(field.Type, field);
        if (scalar is not null)
        {
            text.Append(' ').Append(field.Name).Append(": ").Append(scalar(r)).Append("\n");
            return;
        }

        var element = Scalar(field.Type - 1, field)
            ?? throw new InvalidDataException($"Unknown BSII value type 0x{field.Type:x2} in field '{field.Name}'.");
        var count = Count(r);
        text.Append(' ').Append(field.Name).Append(": ").Append(count).Append("\n");
        for (var i = 0; i < count; i++)
            text.Append(' ').Append(field.Name).Append('[').Append(i).Append("]: ").Append(element(r)).Append("\n");
    }

    private static Func<BinaryReader, string>? Scalar(uint type, Field field) => type switch
    {
        0x01 => r => Quote(String(r)),
        0x03 => r => Encoded(r.ReadUInt64()) is { Length: > 0 } s ? s : "\"\"",
        0x05 => Float,
        0x07 => r => $"({Float(r)}, {Float(r)})",
        0x09 => r => $"({Float(r)}, {Float(r)}, {Float(r)})",
        0x11 => r => $"({r.ReadInt32()}, {r.ReadInt32()}, {r.ReadInt32()})",
        0x17 => r => $"({Float(r)}; {Float(r)}, {Float(r)}, {Float(r)})",
        0x19 => Placement,
        0x25 => r => r.ReadInt32().ToString(CultureInfo.InvariantCulture),
        0x27 or 0x2f => r => r.ReadUInt32() is var v && v == uint.MaxValue ? "nil" : v.ToString(),
        0x29 => r => r.ReadInt16().ToString(CultureInfo.InvariantCulture),
        0x2b => r => r.ReadUInt16() is var v && v == ushort.MaxValue ? "nil" : v.ToString(),
        0x31 => r => r.ReadInt64().ToString(CultureInfo.InvariantCulture),
        0x33 => r => r.ReadUInt64().ToString(CultureInfo.InvariantCulture),
        0x35 => r => r.ReadByte() != 0 ? "true" : "false",
        0x37 => r => field.Ordinals is { } map && map.TryGetValue(r.ReadUInt32(), out var v)
            ? Quote(v)
            : throw new InvalidDataException($"Unknown ordinal in field '{field.Name}'."),
        0x39 or 0x3b or 0x3d => Id,
        _ => null,
    };

    private static Dictionary<uint, string> Ordinals(BinaryReader r)
    {
        var map = new Dictionary<uint, string>();
        for (var i = Count(r); i > 0; i--)
        {
            var key = r.ReadUInt32();
            map[key] = String(r);
        }
        return map;
    }

    // Every element takes at least one byte, so a larger count means a corrupt file.
    private static int Count(BinaryReader r)
    {
        var count = r.ReadUInt32();
        if (count > r.BaseStream.Length - r.BaseStream.Position)
            throw new InvalidDataException($"Invalid element count {count}.");
        return (int)count;
    }

    private static string String(BinaryReader r) => SiiFile.Encoding.GetString(r.ReadBytes(Count(r)));

    private static string Encoded(ulong value)
    {
        var s = new StringBuilder();
        for (; value != 0; value /= 38)
        {
            var index = (int)(value % 38) - 1;
            if (index < 0)
                throw new InvalidDataException("Invalid encoded string.");
            s.Append(Alphabet[index]);
        }
        return s.ToString();
    }

    private static string Id(BinaryReader r)
    {
        int parts = r.ReadByte();
        if (parts == 0)
            return "null";
        if (parts != 0xff)
            return string.Join('.', Enumerable.Range(0, parts).Select(_ => Encoded(r.ReadUInt64())).ToArray());

        var address = r.ReadUInt64();
        var words = new List<string>();
        for (var shift = 48; shift >= 0; shift -= 16)
        {
            var word = (ushort)(address >> shift);
            if (words.Count > 0)
                words.Add(word.ToString("x4"));
            else if (word != 0 || shift == 0)
                words.Add(word.ToString("x"));
        }
        return "_nameless." + string.Join('.', words);
    }

    private static string Float(BinaryReader r) => Format(r.ReadSingle());

    // The game writes whole numbers in decimal and everything else as raw bits, which keeps full precision.
    private static string Format(float v) =>
        v == MathF.Truncate(v) && MathF.Abs(v) < 1e7f
            ? v.ToString("0", CultureInfo.InvariantCulture)
            : $"&{BitConverter.SingleToUInt32Bits(v):x8}";

    // The fourth float packs the high part of x and z (map sector) as two 12-bit values.
    private static string Placement(BinaryReader r)
    {
        var x = r.ReadSingle();
        var y = r.ReadSingle();
        var z = r.ReadSingle();
        var bias = (int)r.ReadSingle();
        x += ((bias & 0xfff) - 2048) << 9;
        z += (((bias >> 12) & 0xfff) - 2048) << 9;
        return $"({Format(x)}, {Format(y)}, {Format(z)}) ({Float(r)}; {Float(r)}, {Float(r)}, {Float(r)})";
    }

    private static string Quote(string s)
    {
        if (s.Length > 0 && s.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            return s;
        var q = new StringBuilder("\"");
        foreach (var c in s)
        {
            if (c is '"' or '\\')
                q.Append('\\').Append(c);
            else if (c is < ' ' or > '~')
                q.Append("\\x").Append(((int)c).ToString("x2"));
            else
                q.Append(c);
        }
        return q.Append('"').ToString();
    }
}
