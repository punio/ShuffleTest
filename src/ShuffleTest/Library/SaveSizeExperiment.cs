using ShuffleTest.Artist;
using ShuffleTest.Published;

namespace ShuffleTest.Library;

/// <summary>曲を固有の ID で保存する場合の保存サイズを、すべての方式について求める。</summary>
public static class SaveSizeExperiment
{
    /// <summary>曲の ID 1 個のバイト数の既定値。GUID を想定。</summary>
    public const int DefaultIdBytes = 16;

    private const int BaseSeed = 12345;
    private static readonly int[] ItemCounts = [100, 1_000, 10_000];

    /// <param name="Name">表示する名前</param>
    /// <param name="Create">曲数を受け取り、方式を作る</param>
    /// <param name="Convert">方式の状態と曲リストから、ID を使った保存データを作る</param>
    /// <param name="SupportsEdit">中断中の曲の増減に対応できるだけの情報を保存しているか（再開処理が実装済みかどうかではない）</param>
    private sealed record Target(
        string Name,
        Func<int, Candidate> Create,
        Func<int[], IReadOnlyList<Guid>, LibraryState> Convert,
        bool SupportsEdit = true);

    public static void Run(int idBytes)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(idBytes, 1);

        var fisherYates = LibraryCandidate.All.Single(c => c.Base == Candidates.FisherYates);
        var waitWeighted = LibraryCandidate.All.Single(c => c.Base == Candidates.WaitWeighted);
        Candidate miller = new("", (items, random, state) => new MillerShufflePlayer(items, random, state));

        List<Target> targets =
        [
            .. LibraryCandidate.All.Select(c => new Target(c.Base.Name, _ => c.Base, c.ToLibraryState)),
            // 残りの曲を保存するのは Fisher-Yates と同じ
            new("アーティスト分散",
                n => new("", (items, random, state) => new ArtistSpreadPlayer(items, Artists(n), random, state)),
                fisherYates.ToLibraryState),
            // 曲ごとの待った回数を保存するのは「待つほど優先」と同じ
            new("待つほど優先＋アーティスト",
                n => new("", (items, random, state) => new ArtistWaitWeightedPlayer(
                    items, Artists(n), random, Candidates.WaitWeightedExcludeCount(n), ArtistCandidates.ArtistPower, state)),
                waitWeighted.ToLibraryState),
            // 状態 = [次が何番目か, 並び全体]
            new("Fewer Repeats 風",
                _ => new("", (items, random, state) => new FreshestShufflePlayer(items, random, 1, state)),
                (state, songs) => new([.. state.Skip(1).Select(i => songs[i])], [.. state.Take(1)])),
            new("Miller Shuffle（番号のみ）", _ => miller, (state, _) => new([], state), SupportsEdit: false),
            // 曲が増減すると番号だけでは元の並びを復元できないので、曲リストも保存する
            new("Miller Shuffle（曲リスト付き）", _ => miller, (state, songs) => new([.. songs], state)),
        ];

        Console.WriteLine($"保存サイズ：曲の ID を {idBytes} バイトとして計算{(idBytes == 16 ? "（GUID）" : "")}。中断する時点で変わる場合は最大値");
        Console.WriteLine();
        ConsoleTable.Print(
            ["名前", "増減対応に必要な情報", .. ItemCounts.Select(n => $"{n:N0}曲")],
            targets.AsParallel().AsOrdered().Select(target => (string[])
            [
                target.Name,
                target.SupportsEdit ? "あり" : "なし",
                .. ItemCounts.Select(n => $"{MaxSize(target, n, idBytes):N0} B"),
            ]).ToList());
    }

    private static int MaxSize(Target target, int itemCount, int idBytes)
    {
        Guid[] songs = [.. Enumerable.Range(0, itemCount).Select(_ => Guid.NewGuid())];
        return ResumeMeter.SampleStates(target.Create(itemCount), itemCount, BaseSeed)
            .Max(state => Size(target.Convert(state, songs), idBytes));
    }

    /// <summary>ID を idBytes バイトとしたときのサイズ。ID があるときは <see cref="LibraryState.Encode"/> と同じ形式で数える。</summary>
    public static int Size(LibraryState state, int idBytes)
    {
        int values = StateCodec.Encode(state.Values).Length;
        return state.Ids.Length == 0 ? values : 4 + state.Ids.Length * idBytes + values;
    }

    /// <summary>10 曲ずつ同じアーティストにする。保存サイズはアーティストの構成によらない。</summary>
    private static int[] Artists(int itemCount) => [.. Enumerable.Range(0, itemCount).Select(i => i / 10)];
}
