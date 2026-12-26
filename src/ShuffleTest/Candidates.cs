using ShuffleTest.Algorithms;

namespace ShuffleTest;

public static class Candidates
{
    /// <summary>実験対象の一覧。アルゴリズムを実装したらここに追加する。</summary>
    public static IReadOnlyList<Candidate> All { get; } =
    [
        new("毎回ランダム", (items, random, _) => new RandomPickPlayer(items, random)),
        new("Fisher-Yates", (items, random, state) => new FisherYatesPlayer(items, random, state)),
        new("直近半分を除外", (items, random, state) => new ExcludeRecentPlayer(items, random, items.Count / 2, state)),
        new("待つほど優先", (items, random, state) => new WaitWeightedPlayer(items, random, items.Count * 3 / 10, state)),
        new("[ダミー] 連番", (items, _, state) => new SequentialPlayer(items, state)),
        new("[ダミー] 同じ値", (items, _, _) => new ConstantPlayer(items)),
    ];
}

/// <summary>動作確認用。先頭から順に返す。</summary>
public sealed class SequentialPlayer(IReadOnlyList<int> items, int[]? state = null) : IShufflePlayer
{
    private int _index = state is null ? 0 : state[0];

    public int Next()
    {
        int value = items[_index];
        _index = _index + 1 == items.Count ? 0 : _index + 1;
        return value;
    }

    public int[] SaveState() => [_index];
}

/// <summary>動作確認用。常に先頭の値を返す。</summary>
public sealed class ConstantPlayer(IReadOnlyList<int> items) : IShufflePlayer
{
    public int Next() => items[0];

    public int[] SaveState() => [];
}
