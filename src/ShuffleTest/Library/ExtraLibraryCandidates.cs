using ShuffleTest.Artist;
using ShuffleTest.Published;

namespace ShuffleTest.Library;

/// <summary>アーティスト実験と公開アルゴリズムの実験で追加した方式の、増減対応版。</summary>
public static class ExtraLibraryCandidates
{
    // どちらも曲リストの「位置」を受け取るので、曲の番号からアーティストを引いて渡す
    public static LibraryCandidate ArtistSpread(ArtistCatalog catalog) => new(
        new("アーティスト分散", (items, random, state) =>
            new ArtistSpreadPlayer(items, ArtistsOf(items, catalog), random, state)),
        LibraryCandidate.SaveFisherYates,
        (saved, songs, random) => RestoreArtistSpread(saved, songs, catalog, random));

    /// <summary>保存するものと再開の仕方は「待つほど優先」と同じ。</summary>
    public static LibraryCandidate ArtistWaitWeighted(ArtistCatalog catalog) => new(
        new("待つほど優先＋アーティスト", (items, random, state) => new ArtistWaitWeightedPlayer(
            items, ArtistsOf(items, catalog), random,
            Candidates.WaitWeightedExcludeCount(items.Count), ArtistCandidates.ArtistPower, state)),
        LibraryCandidate.SaveWaitWeighted,
        LibraryCandidate.RestoreWaitWeighted);

    public static LibraryCandidate FewerRepeats { get; } = new(
        new("Fewer Repeats 風", (items, random, state) =>
            new FreshestShufflePlayer(items, random, PublishedExperiment.CandidateCount, state)),
        SaveFewerRepeats,
        RestoreFewerRepeats);

    public static LibraryCandidate Miller { get; } = new(
        new("Miller Shuffle", (items, random, state) => new MillerShufflePlayer(items, random, state)),
        SaveMiller,
        RestoreMiller);

    private static int[] ArtistsOf(IReadOnlyList<int> items, ArtistCatalog catalog) =>
        [.. items.Select(number => catalog.ByNumber[number])];

    // アーティスト分散：Fisher-Yates と同じものを保存する。
    // 追加された曲は、同じアーティストの曲と隣り合わない位置から選んで差し込む。なければどこでもよい
    private static int[] RestoreArtistSpread(
        LibraryState saved, IReadOnlyList<Guid> songs, ArtistCatalog catalog, Random random)
    {
        var (_, remaining, added) = Split(saved, songs);
        foreach (int song in added)
        {
            int artist = catalog[songs[song]];
            bool SameArtist(int i) => i >= 0 && i < remaining.Count && catalog[songs[remaining[i]]] == artist;
            int[] places = [.. Enumerable.Range(0, remaining.Count + 1).Where(i => !SameArtist(i - 1) && !SameArtist(i))];
            remaining.Insert(
                places.Length > 0 ? places[random.Next(places.Length)] : random.Next(remaining.Count + 1), song);
        }
        return [.. remaining];
    }

    // Fewer Repeats 風：Ids = いまの並び（返し終えた分も、次の並びを選ぶときの履歴になる）。Values = [返し終えた曲数]
    private static LibraryState SaveFewerRepeats(int[] state, IReadOnlyList<Guid> songs) =>
        state is [var index, .. var order] ? new([.. order.Select(i => songs[i])], [index]) : new([], []);

    private static int[] RestoreFewerRepeats(LibraryState saved, IReadOnlyList<Guid> songs, Random random)
    {
        if (saved.Values.Length == 0)
            return []; // まだ何も返していない

        var (played, remaining, added) = Split(saved, songs);
        InsertRandomly(remaining, added, random);
        return [played.Count, .. played, .. remaining];
    }

    // Miller Shuffle：通常は Ids = 曲リスト、Values = [シャッフル番号, 次が何番目か]。
    // 前回の増減から引き継いだ曲が残っていれば、番号では表せないので Fisher-Yates と同じ形で保存する
    private static LibraryState SaveMiller(int[] state, IReadOnlyList<Guid> songs) =>
        state is [_, _, _, ..]
            ? LibraryCandidate.SaveFisherYates(state[2..], songs)
            : new([.. songs], state);

    private static int[] RestoreMiller(LibraryState saved, IReadOnlyList<Guid> songs, Random random)
    {
        if (saved.Values is [var shuffleId, var index])
        {
            if (saved.Ids.SequenceEqual(songs))
                return saved.Values; // 曲リストが同じなら、番号のまま続けられる

            // 番号から元の並びを復元し、返し終えた曲と残りの曲に分ける
            int count = saved.Ids.Length;
            Guid[] order = [.. Enumerable.Range(0, count).Select(i =>
                saved.Ids[(int)MillerShuffle.Pick((uint)i, (uint)shuffleId, (uint)count)])];
            saved = new(order, [index]);
        }

        var (_, remaining, added) = Split(saved, songs);
        InsertRandomly(remaining, added, random);
        // 引き継いだ曲を返し終えたら、すぐに番号を選び直すようにする
        return [0, songs.Count, .. remaining];
    }

    /// <summary>
    /// 「返し終えた曲、残りの曲」の順に並んだ保存データ（Values の先頭が返し終えた曲数）を、新しい曲リストでの位置に直して分ける。
    /// </summary>
    private static (List<int> Played, List<int> Remaining, List<int> Added) Split(
        LibraryState saved, IReadOnlyList<Guid> songs)
    {
        var positions = LibraryCandidate.Positions(songs);
        var known = saved.Ids.ToHashSet();
        return (
            [.. LibraryCandidate.Existing(saved.Ids.Take(saved.Values[0]), positions)],
            [.. LibraryCandidate.Existing(saved.Ids.Skip(saved.Values[0]), positions)],
            [.. Enumerable.Range(0, songs.Count).Where(i => !known.Contains(songs[i]))]);
    }

    /// <summary>追加された曲を、残りの曲のどこかに均等な確率で差し込む。</summary>
    private static void InsertRandomly(List<int> remaining, List<int> added, Random random)
    {
        foreach (int song in added)
            remaining.Insert(random.Next(remaining.Count + 1), song);
    }
}
