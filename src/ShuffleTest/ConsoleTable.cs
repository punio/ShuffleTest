namespace ShuffleTest;

/// <summary>列をそろえた表の出力。</summary>
public static class ConsoleTable
{
    public static void Print(string[] header, IEnumerable<string[]> body)
    {
        string[][] lines = [header, .. body];
        int[] widths = [.. header.Select((_, column) => lines.Max(line => DisplayWidth(line[column])))];
        foreach (var line in lines)
        {
            Console.WriteLine(string.Join("  ", line.Select((cell, column) =>
            {
                string padding = new(' ', widths[column] - DisplayWidth(cell));
                return column == 0 ? cell + padding : padding + cell;
            })));
        }
    }

    // 全角文字は 2 桁分の幅として数える
    private static int DisplayWidth(string text) => text.Sum(c => c >= 0x1100 ? 2 : 1);
}
