namespace ShuffleTest.Library;

/// <summary>
/// 既存の方式に、中断中の曲の増減への対応を加えたもの。再生そのものは <see cref="Base"/> をそのまま使い、
/// 保存時に位置を ID へ、再開時に ID を新しい曲リストでの位置へ変換する。曲リストの ID に重複はないものとする。
/// </summary>
/// <param name="Base">元の方式</param>
/// <param name="ToLibraryState">元の方式の状態と、保存時の曲リストから保存データを作る</param>
/// <param name="ToPlayerState">保存データを、再開時の曲リストに合わせた元の方式の状態に直す</param>
public sealed record LibraryCandidate(
    Candidate Base,
    Func<int[], IReadOnlyList<Guid>, LibraryState> ToLibraryState,
    Func<LibraryState, IReadOnlyList<Guid>, Random, int[]> ToPlayerState)
{
    /// <summary>待つほど優先：追加された曲を、曲数の何倍待っていたことにするか。追加した曲を早めに流すために採用した値。</summary>
    public const int AdoptedAddedWaitFactor = 3;

    /// <summary>待つほど優先（アーティスト付きも）で、追加された曲を曲数の factor 倍待っていたことにする。</summary>
    public LibraryCandidate WithAddedWait(int factor) => this with
    {
        ToPlayerState = (state, songs, _) => RestoreWaitWeighted(state, songs, addedWait: songs.Count * factor),
    };

    public static IReadOnlyList<LibraryCandidate> All { get; } =
    [
        new(Candidates.RandomPick, (_, _) => new([], []), (_, _, _) => []),
        new(Candidates.FisherYates, SaveFisherYates, RestoreFisherYates),
        new(Candidates.ExcludeRecent, SaveExcludeRecent, RestoreExcludeRecent),
        new(Candidates.WaitWeighted, SaveWaitWeighted, RestoreWaitWeighted),
    ];

    // Fisher-Yates：残りの曲だけでは「再生済み」と「新しく追加された曲」を区別できないので、再生済みの曲も保存する。
    // Ids = 再生済みの曲、残りの曲（再生順）。Values = [再生済みの曲数]
    internal static LibraryState SaveFisherYates(int[] remaining, IReadOnlyList<Guid> songs)
    {
        var isRemaining = remaining.ToHashSet();
        Guid[] played = [.. songs.Where((_, i) => !isRemaining.Contains(i))];
        return new([.. played, .. remaining.Select(i => songs[i])], [played.Length]);
    }

    private static int[] RestoreFisherYates(LibraryState state, IReadOnlyList<Guid> songs, Random random)
    {
        var positions = Positions(songs);
        List<int> remaining = [.. Existing(state.Ids.Skip(state.Values[0]), positions)];

        // 追加された曲は、残りの曲のどこかに均等な確率で差し込む
        var known = state.Ids.ToHashSet();
        for (int i = 0; i < songs.Count; i++)
        {
            if (!known.Contains(songs[i]))
                remaining.Insert(random.Next(remaining.Count + 1), i);
        }
        return [.. remaining];
    }

    // 直近を除外：Ids = 直近の曲（古い順）。追加された曲は履歴にないので、そのまま候補になる
    private static LibraryState SaveExcludeRecent(int[] recent, IReadOnlyList<Guid> songs) =>
        new([.. recent.Select(i => songs[i])], []);

    private static int[] RestoreExcludeRecent(LibraryState state, IReadOnlyList<Guid> songs, Random random)
    {
        // 曲が減ると除外する個数も減るので、あふれる分は古い方から捨てる
        return [.. Existing(state.Ids, Positions(songs)).TakeLast(Candidates.ExcludeRecentCount(songs.Count))];
    }

    // 待つほど優先：Ids = すべての曲、Values = 曲ごとの待った回数。
    // 追加された曲は、最初から再生するときと同じく、平均的な間隔（= 曲数）だけ待っていたことにする
    // （過去の実験の結果を保つため、ここでの値は変えない。採用した値は AdoptedAddedWaitFactor）
    internal static LibraryState SaveWaitWeighted(int[] waits, IReadOnlyList<Guid> songs) => new([.. songs], waits);

    internal static int[] RestoreWaitWeighted(LibraryState state, IReadOnlyList<Guid> songs, Random random) =>
        RestoreWaitWeighted(state, songs, addedWait: songs.Count);

    /// <param name="addedWait">追加された曲を、何回待っていたことにするか。大きいほど早く流れる</param>
    internal static int[] RestoreWaitWeighted(LibraryState state, IReadOnlyList<Guid> songs, int addedWait)
    {
        var waits = state.Ids.Zip(state.Values).ToDictionary(x => x.First, x => x.Second);
        return [.. songs.Select(id => waits.GetValueOrDefault(id, addedWait))];
    }

    internal static Dictionary<Guid, int> Positions(IReadOnlyList<Guid> songs) =>
        songs.Index().ToDictionary(x => x.Item, x => x.Index);

    /// <summary>削除された曲を除き、残っている曲の位置を元の順で返す。</summary>
    internal static IEnumerable<int> Existing(IEnumerable<Guid> ids, Dictionary<Guid, int> positions) =>
        ids.Where(positions.ContainsKey).Select(id => positions[id]);
}
