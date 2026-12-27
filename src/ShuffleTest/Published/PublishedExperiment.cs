namespace ShuffleTest.Published;

/// <summary>ネット上で公開されている方式を、基本の実験の 4 方式と同じ条件で比べる実験。</summary>
public static class PublishedExperiment
{
    /// <summary>Fewer Repeats 風：並べ替えの候補を作る数。</summary>
    internal const int CandidateCount = 10;

    private const int ItemCount = 100;
    private const int Draws = 100_000;
    private const int Trials = 10;
    private const int BaseSeed = 12345;
    private const int ResumeInterval = 30;
    private const int ImageDraws = 30_000;
    private static readonly int[] StateSizeItemCounts = [100, 1_000, 10_000];

    private static readonly IReadOnlyList<Candidate> AllCandidates =
    [
        Candidates.RandomPick,
        Candidates.FisherYates,
        Candidates.ExcludeRecent,
        Candidates.WaitWeighted,
        new("Fewer Repeats 風", (items, random, state) => new FreshestShufflePlayer(items, random, CandidateCount, state)),
        new("Miller Shuffle", (items, random, state) => new MillerShufflePlayer(items, random, state)),
    ];

    public static void Run()
    {
        IReadOnlyList<int> items = Array.AsReadOnly(Enumerable.Range(0, ItemCount).ToArray());

        Console.WriteLine($"公開アルゴリズムの実験：数列 0～{ItemCount - 1} / 取得 {Draws:N0} 回 × {Trials} 試行");
#if DEBUG
        Console.WriteLine("※ Debug ビルドです。処理時間は Release ビルドで比較してください。");
#endif

        var outputs = new int[Draws];
        var rows = AllCandidates.Select(candidate =>
        {
            var scores = new ScoreResult[Trials];
            var resumed = new double[Trials];
            for (int trial = 0; trial < Trials; trial++)
            {
                var player = candidate.Create(items, new Random(BaseSeed + trial));
                for (int i = 0; i < outputs.Length; i++)
                    outputs[i] = player.Next();
                scores[trial] = Scorer.Evaluate(outputs, ItemCount);

                ResumeMeter.Fill(outputs, candidate, items, BaseSeed + trial, ResumeInterval);
                resumed[trial] = Scorer.Evaluate(outputs, ItemCount).Score;
            }
            return (
                candidate.Name,
                Scores: scores,
                Resumed: resumed.Average(),
                StateSizes: StateSizeItemCounts
                    .Select(n => ResumeMeter.SampleStates(candidate, n, BaseSeed).Max(s => StateCodec.Encode(s).Length))
                    .ToArray(),
                Performance: PerformanceMeter.Measure(candidate, items, Draws, BaseSeed));
        }).OrderByDescending(r => r.Scores.Average(s => s.Score)).ToList();

        Console.WriteLine();
        Console.WriteLine("■ 採点（基本の実験と同じ減点。全試行の平均）  最長待ち・予測可能は参考値");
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
        Console.WriteLine($"■ 負荷と中断・再開（{ResumeInterval} 回ごとに保存して再開）  保存サイズは最大値");
        ConsoleTable.Print(
            ["名前", "時間/回", "確保/回", "実行後の保持", "中断ありの得点", .. StateSizeItemCounts.Select(n => $"保存 {n:N0}曲")],
            rows.Select(r => (string[])
            [
                r.Name,
                $"{r.Performance.NanosecondsPerNext:F2} ns",
                $"{r.Performance.AllocatedPerNext:F2} B",
                $"{r.Performance.Retained:N0} B",
                $"{r.Resumed:F2}",
                .. r.StateSizes.Select(size => $"{size:N0} B"),
            ]));

        string directory = Path.GetFullPath(Path.Combine("images", "published"));
        Directory.CreateDirectory(directory);
        foreach (var candidate in AllCandidates)
        {
            var player = candidate.Create(items, new Random(BaseSeed));
            var played = new int[ImageDraws];
            for (int i = 0; i < played.Length; i++)
                played[i] = player.Next();
            AppearanceImage.Save(Path.Combine(directory, candidate.Name + ".png"), played, ItemCount);
        }
        Console.WriteLine();
        Console.WriteLine($"■ 出現の画像（{ImageDraws:N0} 回分）: {directory}");
    }
}
