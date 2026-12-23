using System.Buffers.Binary;
using System.Text.RegularExpressions;

namespace TruckSimSaveStudio.Core;

/// <summary>The pictures the map scanner copies out of the installed game: width, height, then BGRA pixels.</summary>
public static class GameIcons
{
    private const int MaxSide = 512;

    /// <summary>The file name of a picture; the input comes from a save.</summary>
    public static string Key(string defPath) => Regex.Replace(defPath.Trim('/').ToLowerInvariant(), "[^a-z0-9._]", "_");

    public static (int Width, int Height, byte[] Pixels)? Read(byte[] data)
    {
        if (data.Length < 8)
            return null;
        var (w, h) = (BinaryPrimitives.ReadInt32LittleEndian(data), BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(4)));
        return w is > 0 and <= MaxSide && h is > 0 and <= MaxSide && data.Length == 8 + w * h * 4
            ? (w, h, data[8..])
            : null;
    }
}
