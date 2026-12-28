using ShuffleTest.Artist;
using ShuffleTest.Library;

namespace ShuffleTest.Final;

/// <summary>
/// 全方式を、同じ条件でまとめて測る。曲・アーティストの減点はこれまでの実験と同じで、
/// 「追加した曲が早めに流れるか」の減点を加える。
/// </summary>
public static class FinalExperiment
{
    private const int Draws = 100_000;
    private const int Trials = 10;
    private const int BaseSeed = 12345;
    private const int EditInterval = 150;
    private const int GapImageDraws = 30_000;
    private const int ArtistImageDraws = 300;

    /// <summary>1 回の中断で削除・追加する曲数。全曲数の 1%。</summary>
    private static int EditSongs(int itemCount) => Math.Max(1, itemCount / 100);

    /// <summary>追加した曲に、何回以内に流れてほしいか。全曲数の 10%。</summary>
    private static int AdditionDeadline(int itemCount) => Math.Max(1, itemCount / 10);

    /// <summary>追加：期限までに流れなかった曲の割合 10% につき 1 点（最大 10 点）。</summary>
    private const double LateAdditionWeight = 10;

    /// <summary>追加された曲を「曲数の何倍待っていたことにするか」の比較。1 倍がこれまでの実験と同じ。</summary>
    private static readonly int[] AddedWaitFactors = [1, 2, 3, 5];

    public static void Run()
    {
        int[] artists = [.. ArtistExperiment.SongsPerArtist.SelectMany((count, artist) => Enumerable.Repeat(artist, count))];
        int itemCount = artists.Length;
        int editSongs = EditSongs(itemCount);
        int deadline = AdditionDeadline(itemCount);
        IReadOnlyList<int> items = Array.AsReadOnly(Enumerable.Range(0, itemCount).ToArray());

        Console.WriteLine($"最終測定：{itemCount} 曲、{ArtistExperiment.SongsPerArtist.Length} 組 / 取得 {Draws:N0} 回 × {Trials} 試行");
#if DEBUG
        Console.WriteLine("※ Debug ビルドです。処理時間は Release ビルドで比較してください。");
#endif

        Func<ArtistCatalog, LibraryCandidate>[] waitWeighted =
        [
            _ => LibraryCandidate.All.Single(c => c.Base == Candidates.WaitWeighted),
            ExtraLibraryCandidates.ArtistWaitWeighted,
        ];
        var waitWeightedNames = waitWeighted.Select(create => create(new ArtistCatalog()).Base.Name).ToHashSet();
        Console.WriteLine($"待つほど優先は、追加された曲を {itemCount * LibraryCandidate.AdoptedAddedWaitFactor} 回待っていたことにする");

        var candidates = LibraryExperiment.AllCandidates
            .Select(create => (Func<ArtistCatalog, LibraryCandidate>)(catalog =>
            {
                var candidate = create(catalog);
                return waitWeightedNames.Contains(candidate.Base.Name)
                    ? candidate.WithAddedWait(LibraryCandidate.AdoptedAddedWaitFactor)
                    : candidate;
            }))
            .Select(create => (Create: create, Fixed: create(CreateCatalog(artists)).Base)).ToList();

        var rows = candidates.AsParallel().AsOrdered().Select(candidate =>
        {
            var plain = Enumerable.Range(0, Trials).Select(trial =>
                ArtistScorer.Evaluate(Play(candidate.Fixed, items, Draws, BaseSeed + trial), artists)).ToArray();
            var edited = Enumerable.Range(0, Trials).Select(trial => LibraryMeter.RunWithArtists(
                candidate.Create, artists, Draws, EditInterval, editSongs, BaseSeed + trial, keepState: true)).ToArray();
            return (candidate.Fixed.Name, Plain: plain, Edited: edited, Late: LateRate(edited, deadline));
        }).ToList();

        Console.WriteLine();
        Console.WriteLine("■ 曲の採点");
        ConsoleTable.Print(
            ["名前", "得点", "連続", "近接", "偏り", "放置", "既視感", "最長待ち"],
            rows.OrderByDescending(r => r.Plain.Average(s => s.Song.Score)).Select(r => new[]
            {
                r.Name,
                $"{r.Plain.Average(s => s.Song.Score):F2}",
                $"-{r.Plain.Average(s => s.Song.ConsecutivePenalty):F2}",
                $"-{r.Plain.Average(s => s.Song.NearPenalty):F2}",
                $"-{r.Plain.Average(s => s.Song.BiasPenalty):F2}",
                $"-{r.Plain.Average(s => s.Song.NeglectPenalty):F2}",
                $"-{r.Plain.Average(s => s.Song.DejaVuPenalty):F2}",
                $"{r.Plain.Max(s => s.Song.LongestWait):N0}回",
            }));

        Console.WriteLine();
        Console.WriteLine("■ アーティストも含めた採点");
        ConsoleTable.Print(
            ["名前", "得点", "曲の得点", "アーティスト連続", "アーティスト近接", "最長連続"],
            rows.OrderByDescending(r => r.Plain.Average(s => s.Score)).Select(r => new[]
            {
                r.Name,
                $"{r.Plain.Average(s => s.Score):F2}",
                $"{r.Plain.Average(s => s.Song.Score):F2}",
                $"-{r.Plain.Average(s => s.ConsecutivePenalty):F2}",
                $"-{r.Plain.Average(s => s.NearPenalty):F2}",
                $"{r.Plain.Max(s => s.LongestRun)}曲",
            }));

        Console.WriteLine();
        Console.WriteLine($"■ 曲の追加・削除（{EditInterval} 回ごとに中断し、{editSongs} 曲を削除、{editSongs} 曲を追加して再開。追加した曲は {deadline} 回以内に流れてほしい）");
        ConsoleTable.Print(
            ["名前", "得点", "増減なし", "増減あり", "追加", "間に合わず", "初回(平均)", "初回(最長)"],
            rows.OrderByDescending(r => r.Edited.Average(e => e.ArtistScore.Score) - LateAdditionWeight * r.Late).Select(r => new[]
            {
                r.Name,
                $"{r.Edited.Average(e => e.ArtistScore.Score) - LateAdditionWeight * r.Late:F2}",
                $"{r.Plain.Average(s => s.Score):F2}",
                $"{r.Edited.Average(e => e.ArtistScore.Score):F2}",
                $"-{LateAdditionWeight * r.Late:F2}",
                $"{r.Late:P0}",
                $"{r.Edited.Average(e => e.Library.AverageFirstWait):F0}回",
                $"{r.Edited.Max(e => e.Library.LongestFirstWait):N0}回",
            }));

        var addedWaitRows =
            from create in waitWeighted
            from factor in AddedWaitFactors
            select (Create: create, Factor: factor);

        Console.WriteLine();
        Console.WriteLine("■ 待つほど優先で、追加した曲の「待っていたことにする回数」を変えた場合");
        ConsoleTable.Print(
            ["名前", "待ち回数", "得点", "増減あり", "追加", "間に合わず", "初回(平均)", "初回(最長)"],
            addedWaitRows.AsParallel().AsOrdered().Select(row =>
            {
                LibraryCandidate Create(ArtistCatalog catalog) => row.Create(catalog).WithAddedWait(row.Factor);
                var edited = Enumerable.Range(0, Trials).Select(trial => LibraryMeter.RunWithArtists(
                    Create, artists, Draws, EditInterval, editSongs, BaseSeed + trial, keepState: true)).ToArray();
                double late = LateRate(edited, deadline);
                double score = edited.Average(e => e.ArtistScore.Score);
                return new[]
                {
                    Create(new ArtistCatalog()).Base.Name,
                    $"{itemCount * row.Factor}回",
                    $"{score - LateAdditionWeight * late:F2}",
                    $"{score:F2}",
                    $"-{LateAdditionWeight * late:F2}",
                    $"{late:P0}",
                    $"{edited.Average(e => e.Library.AverageFirstWait):F0}回",
                    $"{edited.Max(e => e.Library.LongestFirstWait):N0}回",
                };
            }));

        Console.WriteLine();
        Console.WriteLine("■ 負荷");
        ConsoleTable.Print(
            ["名前", "時間/回", "確保/回", "実行後の保持"],
            candidates.Select(candidate =>
            {
                var performance = PerformanceMeter.Measure(candidate.Fixed, items, Draws, BaseSeed);
                return new[]
                {
                    candidate.Fixed.Name,
                    $"{performance.NanosecondsPerNext:F2} ns",
                    $"{performance.AllocatedPerNext:F2} B",
                    $"{performance.Retained:N0} B",
                };
            }));

        string directory = Path.GetFullPath(Path.Combine("images", "final"));
        Directory.CreateDirectory(directory);
        foreach (var candidate in candidates)
        {
            string path = Path.Combine(directory, candidate.Fixed.Name);
            AppearanceImage.Save(path + "-gap.png", Play(candidate.Fixed, items, GapImageDraws, BaseSeed), itemCount);
            ArtistTimelineImage.Save(path + "-artist.png", Play(candidate.Fixed, items, ArtistImageDraws, BaseSeed), artists);
        }
        Console.WriteLine();
        Console.WriteLine($"■ 画像（再登場までの間隔、アーティストの出方）: {directory}");
    }

    /// <summary>追加した曲のうち、期限までに流れなかったものの割合。</summary>
    private static double LateRate(ArtistLibraryResult[] results, int deadline) =>
        results.Average(r => r.Library.FirstWaits.Average(wait => wait > deadline ? 1.0 : 0.0));

    private static ArtistCatalog CreateCatalog(int[] artists)
    {
        var catalog = new ArtistCatalog();
        foreach (int artist in artists)
            catalog.Add(Guid.NewGuid(), artist);
        return catalog;
    }

    private static int[] Play(Candidate candidate, IReadOnlyList<int> items, int draws, int seed)
    {
        var player = candidate.Create(items, new Random(seed));
        var outputs = new int[draws];
        for (int i = 0; i < outputs.Length; i++)
            outputs[i] = player.Next();
        return outputs;
    }
}
