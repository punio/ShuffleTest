namespace ShuffleTest.Algorithms;

/// <summary>直近に返した excludeCount 個を除いた残りから、ランダムに 1 つ選ぶ。</summary>
public sealed class ExcludeRecentPlayer : IShufflePlayer
{
    // 前半が選べる候補、後半が直近に返した分。
    // 候補から選んだものと、直近のうち最も古いものを入れ替えることで、引き直しなしに 1 回で選ぶ。
    private readonly int[] _pool;
    private readonly int _excludeCount;
    private readonly Random _random;
    private int _recentCount;
    private int _oldest; // 直近の中で最も古いものの位置（末尾から数える）

    public ExcludeRecentPlayer(IReadOnlyList<int> items, Random random, int excludeCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(excludeCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(excludeCount, items.Count);
        _pool = [.. items];
        _random = random;
        _excludeCount = excludeCount;
    }

    public int Next()
    {
        int picked = _random.Next(_pool.Length - _recentCount);
        int value = _pool[picked];
        if (_excludeCount == 0)
            return value;

        int slot;
        if (_recentCount < _excludeCount)
        {
            // 履歴がたまるまでは、候補の末尾を履歴に変えていく
            slot = _pool.Length - 1 - _recentCount;
            _recentCount++;
        }
        else
        {
            slot = _pool.Length - 1 - _oldest;
            _oldest = _oldest + 1 == _excludeCount ? 0 : _oldest + 1;
        }

        _pool[picked] = _pool[slot];
        _pool[slot] = value;
        return value;
    }
}
