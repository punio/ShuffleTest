using ShuffleTest.Artist;

namespace ShuffleTest.Library;

/// <param name="Score">採点結果</param>
/// <param name="AverageFirstWait">追加された曲が初めて流れるまでの平均回数</param>
/// <param name="LongestFirstWait">同じく最長の回数（流れる前に削除された曲や、最後まで流れなかった曲の待ちも含む）</param>
/// <param name="FirstWaits">追加された曲ごとの、初めて流れるまでの回数（1 なら追加後すぐ）</param>
public sealed record LibraryResult(
    ScoreResult Score, double AverageFirstWait, int LongestFirstWait, IReadOnlyList<int> FirstWaits);

/// <param name="Library">曲についての結果</param>
/// <param name="ArtistScore">アーティストについての減点も含めた採点結果</param>
public sealed record ArtistLibraryResult(LibraryResult Library, ArtistScoreResult ArtistScore);

/// <summary>曲のアーティスト。実験中に曲が追加されると増えていく。</summary>
public sealed class ArtistCatalog
{
    private readonly List<int> _byNumber = [];
    private readonly Dictionary<Guid, int> _byId = [];

    /// <summary>曲の番号ごとの、アーティストの番号</summary>
    public IReadOnlyList<int> ByNumber => _byNumber;

    public int this[Guid id] => _byId[id];

    public void Add(Guid id, int artist)
    {
        _byNumber.Add(artist);
        _byId.Add(id, artist);
    }
}

/// <summary>中断中に曲が増減する実験。</summary>
public static class LibraryMeter
{
    private sealed record Song(int Number, Guid Id);

    /// <summary>
    /// interval 回ごとに、保存 → 曲の入れ替え（changes 曲を削除し、同じ数を追加）→ 再開を繰り返して採点する。
    /// </summary>
    /// <param name="keepState">false なら、保存データを使わず毎回最初から始める（増減に対応していない場合の比較用）</param>
    public static LibraryResult Run(
        LibraryCandidate candidate, int itemCount, int draws, int interval, int changes, int seed, bool keepState) =>
        Run(candidate, null, itemCount, draws, interval, changes, seed, keepState).Result;

    /// <summary>
    /// アーティストも含めて採点する。追加する曲は、削除した曲と同じアーティストの別の曲とし、アーティストごとの曲数を一定に保つ。
    /// </summary>
    /// <param name="createCandidate">曲のアーティストを受け取り、方式を作る</param>
    /// <param name="initialArtists">最初の曲リストの、アーティストの番号</param>
    public static ArtistLibraryResult RunWithArtists(
        Func<ArtistCatalog, LibraryCandidate> createCandidate, IReadOnlyList<int> initialArtists,
        int draws, int interval, int changes, int seed, bool keepState)
    {
        var catalog = new ArtistCatalog();
        var (result, outputs, periods) = Run(
            createCandidate(catalog), (catalog, initialArtists), initialArtists.Count, draws, interval, changes, seed, keepState);
        return new(result, ArtistScorer.Evaluate(outputs, catalog.ByNumber, initialArtists.Count, periods));
    }

    private static (LibraryResult Result, int[] Outputs, List<SongPeriod> Periods) Run(
        LibraryCandidate candidate, (ArtistCatalog Catalog, IReadOnlyList<int> Initial)? artists,
        int itemCount, int draws, int interval, int changes, int seed, bool keepState)
    {
        var random = new Random(seed); // 曲の入れ替えと、プレイヤーに渡す乱数のシードに使う
        var periods = new List<SongPeriod>();
        var songs = new List<Song>();
        for (int i = 0; i < itemCount; i++)
            AddSong(0, artists?.Initial[i]);

        var outputs = new int[draws];
        var player = Create(null);
        for (int i = 0; i < draws; i++)
        {
            if (i > 0 && i % interval == 0)
            {
                byte[] saved = candidate.ToLibraryState(player.SaveState(), Ids()).Encode();
                var removedArtists = new int?[changes];
                for (int c = 0; c < changes; c++)
                {
                    int removed = random.Next(songs.Count);
                    periods[songs[removed].Number] = periods[songs[removed].Number] with { End = i };
                    removedArtists[c] = artists?.Catalog.ByNumber[songs[removed].Number];
                    songs.RemoveAt(removed);
                }
                for (int c = 0; c < changes; c++)
                    AddSong(i, removedArtists[c]);
                player = Create(keepState ? saved : null);
            }
            outputs[i] = player.Next();
        }

        var firstWaits = FirstWaits(outputs, periods, itemCount);
        var result = new LibraryResult(
            Scorer.Evaluate(outputs, itemCount, periods),
            firstWaits.Where(w => w.Played).Select(w => w.Wait).DefaultIfEmpty().Average(),
            firstWaits.Select(w => w.Wait).DefaultIfEmpty().Max(),
            [.. firstWaits.Select(w => w.Wait)]);
        return (result, outputs, periods);

        void AddSong(int start, int? artist)
        {
            var id = new byte[16];
            random.NextBytes(id);
            songs.Add(new Song(periods.Count, new Guid(id)));
            periods.Add(new SongPeriod(start, draws));
            if (artist is { } a)
                artists!.Value.Catalog.Add(new Guid(id), a);
        }

        Guid[] Ids() => [.. songs.Select(s => s.Id)];

        IShufflePlayer Create(byte[]? saved)
        {
            var playerRandom = new Random(random.Next());
            int[]? state = saved is null
                ? null
                : candidate.ToPlayerState(LibraryState.Decode(saved), Ids(), playerRandom);
            return candidate.Base.Create([.. songs.Select(s => s.Number)], playerRandom, state);
        }
    }

    /// <summary>途中で追加された曲ごとの、初めて流れるまでの回数。</summary>
    private static List<(int Wait, bool Played)> FirstWaits(int[] outputs, List<SongPeriod> periods, int initialCount)
    {
        var first = new int[periods.Count];
        Array.Fill(first, -1);
        for (int i = 0; i < outputs.Length; i++)
        {
            if (first[outputs[i]] < 0)
                first[outputs[i]] = i;
        }
        return [.. Enumerable.Range(initialCount, periods.Count - initialCount).Select(n =>
            first[n] >= 0
                ? (first[n] - periods[n].Start + 1, true)
                : (periods[n].End - periods[n].Start, false))];
    }
}
