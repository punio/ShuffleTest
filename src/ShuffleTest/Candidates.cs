using ShuffleTest.Algorithms;

namespace ShuffleTest;

public static class Candidates
{
    /// <summary>実験対象の一覧。アルゴリズムを実装したらここに追加する。</summary>
    public static IReadOnlyList<Candidate> All { get; } =
    [
        new("毎回ランダム", (items, random) => new RandomPickPlayer(items, random)),
        new("Fisher-Yates", (items, random) => new FisherYatesPlayer(items, random)),
        new("直近半分を除外", (items, random) => new ExcludeRecentPlayer(items, random, items.Count / 2)),
        new("待つほど優先", (items, random) => new WaitWeightedPlayer(items, random, items.Count * 3 / 10)),
        new("[ダミー] 連番", (items, _) => new SequentialPlayer(items)),
        new("[ダミー] 同じ値", (items, _) => new ConstantPlayer(items)),
    ];
}

/// <summary>動作確認用。先頭から順に返す。</summary>
public sealed class SequentialPlayer(IReadOnlyList<int> items) : IShufflePlayer
{
    private int _index;

    public int Next()
    {
        int value = items[_index];
        _index = _index + 1 == items.Count ? 0 : _index + 1;
        return value;
    }
}

/// <summary>動作確認用。常に先頭の値を返す。</summary>
public sealed class ConstantPlayer(IReadOnlyList<int> items) : IShufflePlayer
{
    public int Next() => items[0];
}
