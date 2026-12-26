namespace ShuffleTest.Artist;

/// <summary>
/// アーティストの出方を描いた画像。横：再生順（左が先）。縦：アーティスト（曲数の多い順に上から）。
/// 色はアーティストごとに変え、同じアーティストが続いた 2 曲目以降は白にする。
/// </summary>
public static class ArtistTimelineImage
{
    private const int CellWidth = 3;
    private const int CellHeight = 8;

    public static void Save(string path, ReadOnlySpan<int> outputs, IReadOnlyList<int> artists)
    {
        int artistCount = artists.Max() + 1;
        int width = outputs.Length * CellWidth;
        int height = artistCount * CellHeight;
        var pixels = new byte[width * height * 3]; // 背景は黒

        for (int i = 0; i < outputs.Length; i++)
        {
            int artist = artists[outputs[i]];
            var (r, g, b) = i > 0 && artists[outputs[i - 1]] == artist
                ? ((byte)255, (byte)255, (byte)255)
                : PngWriter.HueToRgb(30 + 270.0 * artist / Math.Max(1, artistCount - 1));
            for (int y = artist * CellHeight; y < (artist + 1) * CellHeight - 1; y++) // 1px は行の区切り
            {
                for (int x = i * CellWidth; x < (i + 1) * CellWidth; x++)
                {
                    int offset = (y * width + x) * 3;
                    pixels[offset] = r;
                    pixels[offset + 1] = g;
                    pixels[offset + 2] = b;
                }
            }
        }
        PngWriter.Write(path, pixels, width, height);
    }
}
