using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace ShuffleTest;

/// <summary>
/// 出現の様子を描いた画像。1 出現 = 1px。
/// 縦：数値（上が 0）。横：その数値の何回目の出現か（左が 1 回目）。色：前回の出現から何回ぶりか。
/// </summary>
public static class AppearanceImage
{
    private const double ShortestHue = 30;
    private const double LongestHue = 300;

    /// <summary>PNG で保存する。横幅は想定出現回数（取得回数 ÷ 個数）で、超えた分は描かない。</summary>
    public static void Save(string path, ReadOnlySpan<int> outputs, int itemCount)
    {
        int width = Math.Max(1, outputs.Length / itemCount);
        int longestGap = itemCount * 2; // 平均の間隔（= 個数）が色の中央に来るようにする。これ以上は同じ色
        var pixels = new byte[width * itemCount * 3]; // RGB、背景は黒
        var counts = new int[itemCount];
        var lastSeen = new int[itemCount];

        for (int i = 0; i < outputs.Length; i++)
        {
            int y = outputs[i];
            int x = counts[y]++;
            int gap = i - lastSeen[y];
            lastSeen[y] = i;
            if (x >= width)
                continue;

            double position = Math.Min(1, (gap - 1) / (longestGap - 1.0));
            var (r, g, b) = x == 0
                ? ((byte)128, (byte)128, (byte)128) // 初回は前回がないので灰色
                : HueToRgb(ShortestHue + (LongestHue - ShortestHue) * position);
            int offset = (y * width + x) * 3;
            pixels[offset] = r;
            pixels[offset + 1] = g;
            pixels[offset + 2] = b;
        }

        WritePng(path, pixels, width, itemCount);
    }

    /// <summary>HSV（S = V = 1）を RGB に変換する。</summary>
    private static (byte R, byte G, byte B) HueToRgb(double hue)
    {
        return (Channel(5), Channel(3), Channel(1));

        byte Channel(int n)
        {
            double k = (n + hue / 60) % 6;
            return (byte)Math.Round(255 * (1 - Math.Clamp(Math.Min(k, 4 - k), 0, 1)));
        }
    }

    private static void WritePng(string path, byte[] rgb, int width, int height)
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
