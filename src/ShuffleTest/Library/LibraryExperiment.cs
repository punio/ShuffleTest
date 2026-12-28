using ShuffleTest.Artist;

namespace ShuffleTest.Library;

/// <summary>曲を GUID で保存し、中断中に曲が増減する実験を、すべての方式で行う。</summary>
public static class LibraryExperiment
{
    private const int Draws = 100_000;
    private const int Trials = 10;
    private const int BaseSeed = 12345;
    private const int EditInterval = 150;
    private const int EditSongs = 5;

    /// <summary>すべての方式。曲のアーティストを受け取って作る。</summary>
    internal static readonly IReadOnlyList<Func<ArtistCatalog, LibraryCandidate>> AllCandidates =
    [
        .. LibraryCandidate.All.Select(c => (Func<ArtistCatalog, LibraryCandidate>)(_ => c)),
        ExtraLibraryCandidates.ArtistSpread,
        ExtraLibraryCandidates.ArtistWaitWeighted,
        _ => ExtraLibraryCandidates.FewerRepeats,
        _ => ExtraLibraryCandidates.Miller,
    ];

    public static void Run()
    {
        int[] artists = [.. ArtistExperiment.SongsPerArtist.SelectMany((count, artist) => Enumerable.Repeat(artist, count))];

        Console.WriteLine($"曲の増減（全方式）：{artists.Length} 曲を GUID で保存し、{EditInterval} 回ごとに中断して {EditSongs} 曲を同じアーティストの別の曲に入れ替え / 取得 {Draws:N0} 回 × {Trials} 試行");

        var rows = AllCandidates.AsParallel().AsOrdered().Select(create =>
        {
            ArtistLibraryResult[] Run(int changes, bool keepState) => [.. Enumerable.Range(0, Trials).Select(trial =>
                LibraryMeter.RunWithArtists(create, artists, Draws, EditInterval, changes, BaseSeed + trial, keepState))];
            return (
                create(new ArtistCatalog()).Base.Name,
                NoEdit: Run(0, true),
                Edited: Run(EditSongs, true),
                Discarded: Run(EditSongs, false));
        }).ToList();

        Console.WriteLine();
        Console.WriteLine("■ 曲の得点（基本の実験と同じ減点）");
        ConsoleTable.Print(
            ["名前", "増減なし", "増減あり", "履歴を破棄", "新曲の初回(平均)", "新曲の初回(最長)"],
            rows.OrderByDescending(r => r.Edited.Average(x => x.Library.Score.Score)).Select(r => new[]
            {
                r.Name,
                $"{r.NoEdit.Average(x => x.Library.Score.Score):F2}",
                $"{r.Edited.Average(x => x.Library.Score.Score):F2}",
                $"{r.Discarded.Average(x => x.Library.Score.Score):F2}",
                $"{r.Edited.Average(x => x.Library.AverageFirstWait):F0}回",
                $"{r.Edited.Max(x => x.Library.LongestFirstWait):N0}回",
            }));

        Console.WriteLine();
        Console.WriteLine("■ アーティストの減点も含めた得点（アーティスト実験と同じ減点）");
        ConsoleTable.Print(
            ["名前", "増減なし", "増減あり", "履歴を破棄", "アーティスト連続", "アーティスト近接"],
            rows.OrderByDescending(r => r.Edited.Average(x => x.ArtistScore.Score)).Select(r => new[]
            {
                r.Name,
                $"{r.NoEdit.Average(x => x.ArtistScore.Score):F2}",
                $"{r.Edited.Average(x => x.ArtistScore.Score):F2}",
                $"{r.Discarded.Average(x => x.ArtistScore.Score):F2}",
                $"-{r.Edited.Average(x => x.ArtistScore.ConsecutivePenalty):F2}",
                $"-{r.Edited.Average(x => x.ArtistScore.NearPenalty):F2}",
            }));
    }
}
