using System.Text;

namespace TruckSimSaveStudio.SiiParser;

/// <summary>SII text split into units. Lines that are not edited are written back exactly as read.</summary>
public sealed class SiiDocument
{
    private readonly List<object> _parts = []; // string (outside units) or SiiUnit
    private readonly Dictionary<string, SiiUnit> _byId = new(StringComparer.Ordinal);

    public IEnumerable<SiiUnit> Units => _parts.OfType<SiiUnit>();

    public SiiUnit? Find(string id) => _byId.GetValueOrDefault(id);

    /// <summary>Adds a unit right after an existing one.</summary>
    public void Add(SiiUnit after, string type, string id, IReadOnlyList<(string Name, string Value)> fields)
    {
        var end = after.Header.EndsWith('\r') ? "\r" : "";
        var unit = new SiiUnit(type, id, $"{type} : {id} {{{end}") { Footer = "}" + end };
        unit.Lines.AddRange(fields.Select(f => $" {f.Name}: {f.Value}{end}"));
        _byId.Add(id, unit);
        _parts.Insert(_parts.IndexOf(after) + 1, unit);
    }

    /// <summary>Removes those of the units that no field points to anymore.</summary>
    public void RemoveUnreferenced(IEnumerable<string> ids)
    {
        var loose = ids.ToHashSet(StringComparer.Ordinal);
        foreach (var line in Units.SelectMany(u => u.Lines))
            loose.Remove(line[(line.IndexOf(':') + 1)..].Trim());
        _parts.RemoveAll(p => p is SiiUnit u && loose.Contains(u.Id));
        foreach (var id in loose)
            _byId.Remove(id);
    }

    public static SiiDocument Parse(string text)
    {
        var document = new SiiDocument();
        SiiUnit? unit = null;
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (unit is null)
            {
                var colon = trimmed.IndexOf(" : ", StringComparison.Ordinal);
                if (colon > 0 && trimmed.EndsWith('{'))
                {
                    unit = new SiiUnit(trimmed[..colon], trimmed[(colon + 3)..^1].Trim(), line);
                    if (!document._byId.TryAdd(unit.Id, unit))
                        throw new InvalidDataException($"Duplicate unit id '{unit.Id}'.");
                }
                else
                {
                    document._parts.Add(line);
                }
            }
            else if (trimmed == "}")
            {
                unit.Footer = line;
                document._parts.Add(unit);
                unit = null;
            }
            else
            {
                if (trimmed.EndsWith('{'))
                    throw new InvalidDataException($"Unit '{unit.Id}' is not closed.");
                // The game rejects the whole file if any line is not "name: value".
                if (trimmed.Length > 0 && !IsAttribute(trimmed))
                    throw new InvalidDataException($"Unit '{unit.Id}' has a line without a field name: {trimmed}");
                unit.Lines.Add(line);
            }
        }

        if (unit is not null)
            throw new InvalidDataException($"Unit '{unit.Id}' is not closed.");
        if (!text.StartsWith("SiiNunit", StringComparison.Ordinal))
            throw new InvalidDataException("Missing SiiNunit header.");
        return document;
    }

    private static bool IsAttribute(string line)
    {
        var colon = line.IndexOf(':');
        return colon > 0 && line.AsSpan(0, colon).IndexOfAny(' ', '"') < 0;
    }

    public override string ToString()
    {
        var text = new StringBuilder();
        foreach (var part in _parts)
        {
            if (part is SiiUnit u)
            {
                text.Append(u.Header).Append('\n');
                foreach (var line in u.Lines)
                    text.Append(line).Append('\n');
                text.Append(u.Footer).Append('\n');
            }
            else
            {
                text.Append((string)part).Append('\n');
            }
        }
        return text.ToString(0, text.Length - 1); // Split() yields one more piece than there are newlines
    }
}

public sealed class SiiUnit(string type, string id, string header)
{
    public string Type { get; } = type;
    public string Id { get; } = id;
    internal string Header { get; } = header;
    internal string Footer { get; set; } = "}";
    internal List<string> Lines { get; } = [];

    public string? Get(string key)
    {
        var i = IndexOf(key);
        return i < 0 ? null : Lines[i][(Lines[i].IndexOf(':') + 1)..].Trim();
    }

    /// <summary>Changes an existing field. Missing fields are not invented.</summary>
    public void Set(string key, string value)
    {
        var i = IndexOf(key);
        if (i < 0)
            throw new KeyNotFoundException($"Unit '{Id}' ({Type}) has no field '{key}'.");
        if (value.AsSpan().IndexOfAny('\r', '\n') >= 0)
            throw new ArgumentException("A value cannot contain a line break.", nameof(value));
        var end = Lines[i].EndsWith('\r') ? "\r" : "";
        Lines[i] = $"{Lines[i][..(Lines[i].IndexOf(':') + 1)]} {value}{end}";
    }

    // One pass: the game has arrays with thousands of entries.
    public IReadOnlyList<string> GetArray(string key)
    {
        var values = new string?[Count(key)];
        var prefix = key + "[";
        foreach (var raw in Lines)
        {
            var line = raw.AsSpan().Trim();
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
                continue;
            var close = line.IndexOf("]:", StringComparison.Ordinal);
            if (close > 0 && int.TryParse(line[prefix.Length..close], out var i) && i >= 0 && i < values.Length)
                values[i] = line[(close + 2)..].Trim().ToString();
        }
        return [.. values.Select((v, i) => v ?? throw new InvalidDataException($"Unit '{Id}': '{key}[{i}]' is missing."))];
    }

    public void SetArray(string key, IReadOnlyList<string> values)
    {
        _ = Count(key); // refuses a field that is not an array
        var prefix = key + "[";
        Lines.RemoveAll(line => line.AsSpan().TrimStart().StartsWith(prefix, StringComparison.Ordinal)); // one pass
        Set(key, values.Count.ToString());
        var at = IndexOf(key);
        var end = Lines[at].EndsWith('\r') ? "\r" : "";
        Lines.InsertRange(at + 1, values.Select((v, i) => $" {key}[{i}]: {v}{end}"));
    }

    private int Count(string key) =>
        int.TryParse(Get(key), out var n) && n >= 0 && n <= Lines.Count
            ? n
            : throw new InvalidDataException($"Unit '{Id}' has no array '{key}'.");

    private int IndexOf(string key)
    {
        for (var i = 0; i < Lines.Count; i++)
        {
            var line = Lines[i].AsSpan().TrimStart();
            if (line.Length > key.Length && line[key.Length] == ':' && line.StartsWith(key, StringComparison.Ordinal))
                return i;
        }
        return -1;
    }
}
