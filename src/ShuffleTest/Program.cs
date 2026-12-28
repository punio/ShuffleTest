using System.Text;
using ShuffleTest;
using ShuffleTest.Artist;
using ShuffleTest.Final;
using ShuffleTest.Library;
using ShuffleTest.Published;
using ShuffleTest.Seed;

const int ItemCount = 100;   // 渡す数列は 0～99
const int Draws = 100_000;   // 1 試行で「次の数値を取得」する回数
const int Trials = 10;       // 乱数シードを変えて繰り返す回数
const int BaseSeed = 12345;
const int ResumeInterval = 30;  // 中断・再開の実験で、何回ごとに中断するか
const int EditInterval = 150;   // 曲の増減の実験で、何回ごとに中断して曲を入れ替えるか
const int EditSongs = 5;        // 1 回の入れ替えで削除・追加する曲数
int[] stateSizeItemCounts = [100, 1_000, 10_000]; // 保存サイズを測る曲数
const int ImageDraws = 30_000; // 画像に描く取得回数。画像の横幅は ImageDraws / ItemCount px

Console.OutputEncoding = Encoding.UTF8;

if (args is ["artist"])
{
    ArtistExperiment.Run();
    return;
}

if (args is ["published"])
{
    PublishedExperiment.Run();
    return;
}

if (args is ["library"])
{
    LibraryExperiment.Run();
    return;
}

if (args is ["seed"])
{
    SeedExperiment.Run();
    return;
}

if (args is ["final"])
{
    FinalExperiment.Run();
    return;
}

if (args is ["size", ..])
{
    // 「size 8」のように、ID のバイト数を指定できる
    SaveSizeExperiment.Run(args.Length > 1 ? int.Parse(args[1]) : SaveSizeExperiment.DefaultIdBytes);
    return;
}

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
ConsoleTable.Print(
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
ConsoleTable.Print(
    ["名前", "時間/回", "確保/回", "生成時の確保", "実行後の保持"],
    rows.Select(r => new[]
    {
        r.Name,
        $"{r.Performance.NanosecondsPerNext:F2} ns",
        $"{r.Performance.AllocatedPerNext:F2} B",
        $"{r.Performance.CreateAllocated:N0} B",
        $"{r.Performance.Retained:N0} B",
    }));

var sampledStates = Candidates.All.ToDictionary(
    c => c.Name,
    c => stateSizeItemCounts.Select(n => ResumeMeter.SampleStates(c, n, BaseSeed)).ToArray());

Console.WriteLine();
Console.WriteLine($"■ 中断・再開（{ResumeInterval} 回ごとに保存して再開）  保存サイズは最大値");
ConsoleTable.Print(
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
            .. sampledStates[r.Name].Select(states => $"{states.Max(s => StateCodec.Encode(s).Length):N0} B"),
        ];
    }));

Console.WriteLine();
Console.WriteLine($"■ 中断中の曲の増減（{EditInterval} 回ごとに {EditSongs} 曲を入れ替え）  保存サイズは ID を 16 バイトとした最大値");
ConsoleTable.Print(
    ["名前", "増減なし", "対応版", "履歴を破棄", "新曲の初回(平均)", "新曲の初回(最長)", .. stateSizeItemCounts.Select(n => $"{n:N0}曲")],
    LibraryCandidate.All
        .Select(candidate =>
        {
            LibraryResult[] Run(bool keepState) => [.. Enumerable.Range(0, Trials).Select(trial =>
                LibraryMeter.Run(candidate, ItemCount, Draws, EditInterval, EditSongs, BaseSeed + trial, keepState))];
            return (Candidate: candidate, Kept: Run(true), Discarded: Run(false));
        })
        .OrderByDescending(r => r.Kept.Average(k => k.Score.Score))
        .Select(r => (string[])
        [
            r.Candidate.Base.Name,
            $"{rows.Single(row => row.Name == r.Candidate.Base.Name).Scores.Average(s => s.Score):F2}",
            $"{r.Kept.Average(k => k.Score.Score):F2}",
            $"{r.Discarded.Average(d => d.Score.Score):F2}",
            $"{r.Kept.Average(k => k.AverageFirstWait):F0}回",
            $"{r.Kept.Max(k => k.LongestFirstWait):N0}回",
            .. stateSizeItemCounts.Zip(sampledStates[r.Candidate.Base.Name], (n, states) =>
            {
                Guid[] ids = [.. Enumerable.Range(0, n).Select(_ => Guid.NewGuid())];
                return $"{states.Max(s => r.Candidate.ToLibraryState(s, ids).Encode().Length):N0} B";
            }),
        ]));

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
