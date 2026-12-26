namespace ShuffleTest.Algorithms;

/// <summary>
/// 待っているものほど選ばれやすくする。
/// 直近 excludeCount 個は選ばず、残りは「待った回数 - excludeCount」の 2 乗に比例した確率で選ぶ。
/// </summary>
public sealed class WaitWeightedPlayer : IShufflePlayer
{
    private readonly IReadOnlyList<int> _items;
    private readonly long[] _lastPlayed; // 最後に返した時点
    private readonly long[] _weights;
    private readonly int _excludeCount;
    private readonly Random _random;
    private long _now;

    public WaitWeightedPlayer(IReadOnlyList<int> items, Random random, int excludeCount, int[]? state = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(excludeCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(excludeCount, items.Count);
        if (state is not null
            && (state.Length != items.Count || state.Min() < 1 || state.Max() <= excludeCount))
            throw new InvalidDataException("保存データが数列と合いません。");

        _items = items;
        _random = random;
        _excludeCount = excludeCount;
        _weights = new long[items.Count];
        _lastPlayed = new long[items.Count];
        for (int i = 0; i < _lastPlayed.Length; i++)
            _lastPlayed[i] = -(state?[i] ?? items.Count); // 最初から始めるときは、全部が平均的な間隔だけ待っていたことにする
    }

    public int Next()
    {
        long total = 0;
        for (int i = 0; i < _weights.Length; i++)
        {
            long wait = Math.Max(0, _now - _lastPlayed[i] - _excludeCount);
            total += _weights[i] = wait * wait;
        }

        // 重みを幅とみなして並べ、その上の 1 点を選ぶ
        long point = _random.NextInt64(total);
        int picked = 0;
        while (point >= _weights[picked])
            point -= _weights[picked++];

        _lastPlayed[picked] = _now++;
        return _items[picked];
    }

    /// <summary>曲ごとの待った回数を保存する。</summary>
    public int[] SaveState() => [.. _lastPlayed.Select(last => (int)Math.Min(int.MaxValue, _now - last))];
}
