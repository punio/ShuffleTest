namespace ShuffleTest.Artist;

public static class ArtistCandidates
{
    /// <summary>「待つほど優先＋アーティスト」で、アーティストの係数を何乗するか。</summary>
    public const double ArtistPower = 2;

    /// <summary>
    /// アーティスト実験の対象。基本の実験の 4 方式（アーティストを考慮しない）に、考慮する方式を加えたもの。
    /// </summary>
    /// <param name="artists">曲の位置ごとの、アーティストの番号</param>
    public static IReadOnlyList<Candidate> Create(IReadOnlyList<int> artists) =>
    [
        Candidates.RandomPick,
        Candidates.FisherYates,
        Candidates.ExcludeRecent,
        Candidates.WaitWeighted,
        new("アーティスト分散", (items, random, state) => new ArtistSpreadPlayer(items, artists, random, state)),
        new("待つほど優先＋アーティスト", (items, random, state) => new ArtistWaitWeightedPlayer(
            items, artists, random, Candidates.WaitWeightedExcludeCount(items.Count), ArtistPower, state)),
    ];
}
