using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace TruckSimSaveStudio.SiiParser;

/// <summary>Turns any supported .sii file (text, BSII, encrypted) into SII text.</summary>
public static class SiiFile
{
    // Public key of the save container, as published by TheLazyTomcat's SII_Decrypt.
    private static readonly byte[] Key =
    [
        0x2a, 0x5f, 0xcb, 0x17, 0x91, 0xd2, 0x2f, 0xb6, 0x02, 0x45, 0xb3, 0xd8, 0x36, 0x9e, 0xd0, 0xb2,
        0xc2, 0x73, 0x71, 0x56, 0x3f, 0xbf, 0x1f, 0x3c, 0x9e, 0xdf, 0x6b, 0x11, 0x82, 0x5a, 0x5d, 0x0a,
    ];

    private const int HeaderSize = 56;
    private const int MaxSize = 512 * 1024 * 1024;

    /// <summary>Latin-1 keeps every byte, so untouched text is written back exactly.</summary>
    public static readonly Encoding Encoding = Encoding.Latin1;

    public static string ReadText(byte[] data)
    {
        if (HasSignature(data, "ScsC"))
            data = Decrypt(data);
        if (HasSignature(data, "BSII"))
            return Bsii.ToText(data);
        if (HasSignature(data, "SiiN"))
            return Encoding.GetString(data);
        throw new InvalidDataException(data.Length == 0 ? "The file is empty." : "Unknown SII format.");
    }

    private static bool HasSignature(byte[] data, string signature) =>
        data.Length >= 4 && Encoding.GetString(data, 0, 4) == signature;

    private static byte[] Decrypt(byte[] data)
    {
        if (data.Length <= HeaderSize)
            throw new InvalidDataException("Encrypted file is truncated.");
        var size = BitConverter.ToUInt32(data, 52);
        if (size > MaxSize)
            throw new InvalidDataException($"Declared size {size} is too large.");

        using var aes = Aes.Create();
        aes.Key = Key;
        var compressed = aes.DecryptCbc(data.AsSpan(HeaderSize), data.AsSpan(36, 16));

        var plain = new byte[size];
        using var zlib = new ZLibStream(new MemoryStream(compressed), CompressionMode.Decompress);
        zlib.ReadExactly(plain);
        if (zlib.ReadByte() != -1)
            throw new InvalidDataException("Decompressed data is longer than declared.");
        return plain;
    }
}
