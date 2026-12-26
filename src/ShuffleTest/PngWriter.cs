using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace ShuffleTest;

/// <summary>PNG 画像の出力。</summary>
public static class PngWriter
{
    /// <summary>HSV（S = V = 1）を RGB に変換する。</summary>
    public static (byte R, byte G, byte B) HueToRgb(double hue)
    {
        return (Channel(5), Channel(3), Channel(1));

        byte Channel(int n)
        {
            double k = (n + hue / 60) % 6;
            return (byte)Math.Round(255 * (1 - Math.Clamp(Math.Min(k, 4 - k), 0, 1)));
        }
    }

    /// <param name="rgb">左上から右へ、1 画素 3 バイトで並べたもの</param>
    public static void Write(string path, byte[] rgb, int width, int height)
    {
        using var file = File.Create(path);
        file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8; // 1 色 8 ビット
        header[9] = 2; // RGB
        WriteChunk(file, "IHDR", header);

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            for (int y = 0; y < height; y++)
            {
                zlib.WriteByte(0); // フィルターなし
                zlib.Write(rgb, y * width * 3, width * 3);
            }
        }
        WriteChunk(file, "IDAT", compressed.ToArray());
        WriteChunk(file, "IEND", []);
    }

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        byte[] body = [.. Encoding.ASCII.GetBytes(type), .. data];
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        stream.Write(number);
        stream.Write(body);
        BinaryPrimitives.WriteUInt32BigEndian(number, Crc32(body));
        stream.Write(number);
    }

    private static uint Crc32(byte[] data)
    {
        uint crc = uint.MaxValue;
        foreach (byte value in data)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        }
        return ~crc;
    }
}
