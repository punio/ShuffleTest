namespace ShuffleTest.Algorithms;

/// <summary>
/// 待っているものほど選ばれやすくする。
/// 直近 excludeCount 個は選ばず、残りは「待った回数 - excludeCount」の 2 乗に比例した確率で選ぶ。
/// </summary>
public sealed class WaitWeightedPlayer : IShufflePlayer
{
    private readonly int[] _items;
    private readonly long[] _lastPlayed; // 最後に返した時点
    private readonly long[] _weights;
    private readonly int _excludeCount;
    private readonly Random _random;
    private long _now;

    public WaitWeightedPlayer(IReadOnlyList<int> items, Random random, int excludeCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(excludeCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(excludeCount, items.Count);
        _items = [.. items];
        _random = random;
        _excludeCount = excludeCount;
        _weights = new long[_items.Length];
        _lastPlayed = new long[_items.Length];
        Array.Fill(_lastPlayed, -_items.Length); // 開始時は、全部が平均的な間隔だけ待っていたことにする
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
}
