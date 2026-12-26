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
                : PngWriter.HueToRgb(ShortestHue + (LongestHue - ShortestHue) * position);
            int offset = (y * width + x) * 3;
            pixels[offset] = r;
            pixels[offset + 1] = g;
            pixels[offset + 2] = b;
        }

        PngWriter.Write(path, pixels, width, itemCount);
    }
}
