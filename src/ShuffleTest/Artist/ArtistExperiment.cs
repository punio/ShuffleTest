namespace ShuffleTest.Artist;

/// <summary>曲にアーティストを持たせ、同じアーティストの偏りも採点する実験。</summary>
public static class ArtistExperiment
{
    /// <summary>アーティストごとの曲数。合計 100 曲。</summary>
    internal static readonly int[] SongsPerArtist = [20, 15, 10, 10, 8, 7, 5, 5, 4, 4, 3, 3, 2, 2, 1, 1];

    private const int Draws = 100_000;
    private const int Trials = 10;
    private const int BaseSeed = 12345;
    private const int ResumeInterval = 30;
    private const int ImageDraws = 300; // 画像に描く曲数

    public static void Run()
    {
        // 曲 0～19 がアーティスト 0、曲 20～34 がアーティスト 1、…
        int[] artists = [.. SongsPerArtist.SelectMany((count, artist) => Enumerable.Repeat(artist, count))];
        IReadOnlyList<int> items = Array.AsReadOnly(Enumerable.Range(0, artists.Length).ToArray());

        Console.WriteLine($"アーティスト実験：{artists.Length} 曲、{SongsPerArtist.Length} 組（曲数 {string.Join("・", SongsPerArtist)}） / 取得 {Draws:N0} 回 × {Trials} 試行");
#if DEBUG
        Console.WriteLine("※ Debug ビルドです。処理時間は Release ビルドで比較してください。");
#endif

        var candidates = ArtistCandidates.Create(artists);
        var outputs = new int[Draws];
        var rows = candidates.Select(candidate =>
        {
            var scores = new ArtistScoreResult[Trials];
            var resumed = new double[Trials];
            for (int trial = 0; trial < Trials; trial++)
            {
                var player = candidate.Create(items, new Random(BaseSeed + trial));
                for (int i = 0; i < outputs.Length; i++)
                    outputs[i] = player.Next();
                scores[trial] = ArtistScorer.Evaluate(outputs, artists);

                ResumeMeter.Fill(outputs, candidate, items, BaseSeed + trial, ResumeInterval);
                resumed[trial] = ArtistScorer.Evaluate(outputs, artists).Score;
            }
            return (
                candidate.Name,
                Scores: scores,
                Resumed: resumed.Average(),
                StateSize: ResumeMeter.SampleStates(candidate, items.Count, BaseSeed).Max(s => StateCodec.Encode(s).Length),
                Performance: PerformanceMeter.Measure(candidate, items, Draws, BaseSeed));
        }).OrderByDescending(r => r.Scores.Average(s => s.Score)).ToList();

        Console.WriteLine();
        Console.WriteLine("■ 採点（全試行の平均）  得点 = 曲の得点 - 連続 - 近接。最長連続・間隔のばらつきは参考値");
        ConsoleTable.Print(
            ["名前", "得点", "最低", "最高", "曲の得点", "アーティスト連続", "アーティスト近接", "最長連続", "間隔のばらつき"],
            rows.Select(r => new[]
            {
                r.Name,
                $"{r.Scores.Average(s => s.Score):F2}",
                $"{r.Scores.Min(s => s.Score):F2}",
                $"{r.Scores.Max(s => s.Score):F2}",
                $"{r.Scores.Average(s => s.Song.Score):F2}",
                $"-{r.Scores.Average(s => s.ConsecutivePenalty):F2}",
                $"-{r.Scores.Average(s => s.NearPenalty):F2}",
                $"{r.Scores.Max(s => s.LongestRun)}曲",
                $"{r.Scores.Average(s => s.GapVariation):F2}",
            }));

        Console.WriteLine();
        Console.WriteLine("■ 曲の得点の内訳（基本の実験と同じ減点）");
        ConsoleTable.Print(
            ["名前", "連続", "近接", "偏り", "既視感", "放置", "最長待ち"],
            rows.Select(r => new[]
            {
                r.Name,
                $"-{r.Scores.Average(s => s.Song.ConsecutivePenalty):F2}",
                $"-{r.Scores.Average(s => s.Song.NearPenalty):F2}",
                $"-{r.Scores.Average(s => s.Song.BiasPenalty):F2}",
                $"-{r.Scores.Average(s => s.Song.DejaVuPenalty):F2}",
                $"-{r.Scores.Average(s => s.Song.NeglectPenalty):F2}",
                $"{r.Scores.Max(s => s.Song.LongestWait):N0}回",
            }));

        Console.WriteLine();
        Console.WriteLine($"■ 負荷と中断・再開（{ResumeInterval} 回ごとに保存して再開）");
        ConsoleTable.Print(
            ["名前", "時間/回", "確保/回", "実行後の保持", "中断ありの得点", "保存サイズ"],
            rows.Select(r => new[]
            {
                r.Name,
                $"{r.Performance.NanosecondsPerNext:F2} ns",
                $"{r.Performance.AllocatedPerNext:F2} B",
                $"{r.Performance.Retained:N0} B",
                $"{r.Resumed:F2}",
                $"{r.StateSize:N0} B",
            }));

        string directory = Path.GetFullPath(Path.Combine("images", "artist"));
        Directory.CreateDirectory(directory);
        foreach (var candidate in candidates)
        {
            var player = candidate.Create(items, new Random(BaseSeed));
            var played = new int[ImageDraws];
            for (int i = 0; i < played.Length; i++)
                played[i] = player.Next();
            ArtistTimelineImage.Save(Path.Combine(directory, candidate.Name + ".png"), played, artists);
        }
        Console.WriteLine();
        Console.WriteLine($"■ アーティストの出方の画像（最初の {ImageDraws} 曲）: {directory}");
    }
}
