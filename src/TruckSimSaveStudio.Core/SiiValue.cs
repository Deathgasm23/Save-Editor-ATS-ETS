using System.Globalization;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>Outcome of one bulk operation.</summary>
public sealed record BulkResult(int Selected, int Modified, int AlreadyDone, int Skipped)
{
    /// <summary>Applies a change to each id. The change returns true (changed), false (nothing to do) or null (not possible).</summary>
    public static BulkResult Apply<T>(IEnumerable<T> items, Func<T, bool?> change)
    {
        int selected = 0, modified = 0, done = 0, skipped = 0;
        foreach (var item in items)
        {
            selected++;
            switch (change(item))
            {
                case true: modified++; break;
                case false: done++; break;
                default: skipped++; break;
            }
        }
        return new BulkResult(selected, modified, done, skipped);
    }
}

internal static class SiiValue
{
    /// <summary>SII floats are decimal or "&amp;" followed by the raw IEEE bits.</summary>
    public static float Float(string? value) => value switch
    {
        null => 0,
        ['&', .. var hex] => BitConverter.UInt32BitsToSingle(Convert.ToUInt32(hex, 16)),
        _ => float.Parse(value, CultureInfo.InvariantCulture),
    };

    public static string Format(float v) =>
        v == MathF.Truncate(v) && MathF.Abs(v) < 1e7f
            ? v.ToString("0", CultureInfo.InvariantCulture)
            : $"&{BitConverter.SingleToUInt32Bits(v):x8}";

    public static SiiUnit Single(this SiiDocument document, string type) =>
        document.Units.SingleOrDefault(u => u.Type == type)
        ?? throw new InvalidDataException($"The save has no '{type}' unit.");

    public static IReadOnlyList<string> ArrayOrEmpty(this SiiUnit unit, string key) =>
        unit.Get(key) is null ? [] : unit.GetArray(key);

    /// <summary>Sets a field that exists. Returns true if the value was different.</summary>
    public static bool Change(this SiiUnit unit, string key, string value)
    {
        if (unit.Get(key) is not { } old || old == value)
            return false;
        unit.Set(key, value);
        return true;
    }
}
