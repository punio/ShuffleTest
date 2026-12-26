using System.Text;
using ShuffleTest;

const int ItemCount = 100;   // 渡す数列は 0～99
const int Draws = 100_000;   // 1 試行で「次の数値を取得」する回数
const int Trials = 10;       // 乱数シードを変えて繰り返す回数
const int BaseSeed = 12345;
const int ResumeInterval = 30;  // 中断・再開の実験で、何回ごとに中断するか
int[] stateSizeItemCounts = [100, 1_000, 10_000]; // 保存サイズを測る曲数
const int ImageDraws = 30_000; // 画像に描く取得回数。画像の横幅は ImageDraws / ItemCount px

Console.OutputEncoding = Encoding.UTF8;

IReadOnlyList<int> items = Array.AsReadOnly(Enumerable.Range(0, ItemCount).ToArray());

Console.WriteLine($"数列 0～{ItemCount - 1} / 取得 {Draws:N0} 回 × {Trials} 試行 / 近接の範囲 {ScoringRules.NearWindow(ItemCount)} 回以内");
#if DEBUG
Console.WriteLine("※ Debug ビルドです。処理時間は Release ビルドで比較してください。");
#endif

var rows = new List<(string Name, ScoreResult[] Scores, PerformanceResult Performance)>();
foreach (var candidate in Candidates.All)
{
    var scores = new ScoreResult[Trials];
    var outputs = new int[Draws];
    for (int trial = 0; trial < Trials; trial++)
    {
        var player = candidate.Create(items, new Random(BaseSeed + trial));
        for (int i = 0; i < outputs.Length; i++)
            outputs[i] = player.Next();
        scores[trial] = Scorer.Evaluate(outputs, ItemCount);
    }
    rows.Add((candidate.Name, scores, PerformanceMeter.Measure(candidate, items, Draws, BaseSeed)));
}

rows = [.. rows.OrderByDescending(r => r.Scores.Average(s => s.Score))];

Console.WriteLine();
Console.WriteLine("■ 採点（全試行の平均）  最長待ち・予測可能は参考値で、点数には含まない");
PrintTable(
    ["名前", "得点", "最低", "最高", "連続", "近接", "偏り", "既視感", "放置", "最長待ち", "予測可能"],
    rows.Select(r => new[]
    {
        r.Name,
        $"{r.Scores.Average(s => s.Score):F2}",
        $"{r.Scores.Min(s => s.Score):F2}",
        $"{r.Scores.Max(s => s.Score):F2}",
        $"-{r.Scores.Average(s => s.ConsecutivePenalty):F2}",
        $"-{r.Scores.Average(s => s.NearPenalty):F2}",
        $"-{r.Scores.Average(s => s.BiasPenalty):F2}",
        $"-{r.Scores.Average(s => s.DejaVuPenalty):F2}",
        $"-{r.Scores.Average(s => s.NeglectPenalty):F2}",
        $"{r.Scores.Max(s => s.LongestWait):N0}回",
        $"{r.Scores.Average(s => s.Predictability):P1}",
    }));

Console.WriteLine();
Console.WriteLine("■ 負荷");
PrintTable(
    ["名前", "時間/回", "確保/回", "生成時の確保", "実行後の保持"],
    rows.Select(r => new[]
    {
        r.Name,
        $"{r.Performance.NanosecondsPerNext:F2} ns",
        $"{r.Performance.AllocatedPerNext:F2} B",
        $"{r.Performance.CreateAllocated:N0} B",
        $"{r.Performance.Retained:N0} B",
    }));

Console.WriteLine();
Console.WriteLine($"■ 中断・再開（{ResumeInterval} 回ごとに保存して再開）  保存サイズは最大値");
PrintTable(
    ["名前", "中断なし", "中断あり", .. stateSizeItemCounts.Select(n => $"{n:N0}曲")],
    rows.Select(r =>
    {
        var candidate = Candidates.All.Single(c => c.Name == r.Name);
        var outputs = new int[Draws];
        double resumed = Enumerable.Range(0, Trials).Average(trial =>
        {
            ResumeMeter.Fill(outputs, candidate, items, BaseSeed + trial, ResumeInterval);
            return Scorer.Evaluate(outputs, ItemCount).Score;
        });
        return (string[])
        [
            r.Name,
            $"{r.Scores.Average(s => s.Score):F2}",
            $"{resumed:F2}",
            .. stateSizeItemCounts.Select(n => $"{ResumeMeter.MaxStateSize(candidate, n, BaseSeed):N0} B"),
        ];
    }));

string imageDirectory = Path.GetFullPath("images");
Directory.CreateDirectory(imageDirectory);
foreach (var candidate in Candidates.All)
{
    var player = candidate.Create(items, new Random(BaseSeed));
    var outputs = new int[ImageDraws];
    for (int i = 0; i < outputs.Length; i++)
        outputs[i] = player.Next();
    string fileName = string.Join("_", candidate.Name.Split(Path.GetInvalidFileNameChars()));
    AppearanceImage.Save(Path.Combine(imageDirectory, fileName + ".png"), outputs, ItemCount);
}
Console.WriteLine();
Console.WriteLine($"■ 出現の画像（{ImageDraws:N0} 回分）: {imageDirectory}");

static void PrintTable(string[] header, IEnumerable<string[]> body)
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
static int DisplayWidth(string text) => text.Sum(c => c >= 0x1100 ? 2 : 1);
