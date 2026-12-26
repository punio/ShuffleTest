namespace ShuffleTest.Algorithms;

/// <summary>直近に返した excludeCount 個を除いた残りから、ランダムに 1 つ選ぶ。</summary>
public sealed class ExcludeRecentPlayer : IShufflePlayer
{
    // _items での位置。前半が選べる候補、後半が直近に返した分。
    // 候補から選んだものと、直近のうち最も古いものを入れ替えることで、引き直しなしに 1 回で選ぶ。
    private readonly int[] _pool;
    private readonly IReadOnlyList<int> _items;
    private readonly int _excludeCount;
    private readonly Random _random;
    private int _recentCount;
    private int _oldest; // 直近の中で最も古いものの位置（末尾から数える）

    public ExcludeRecentPlayer(IReadOnlyList<int> items, Random random, int excludeCount, int[]? state = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(excludeCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(excludeCount, items.Count);
        int[] recent = state ?? [];
        if (recent.Length > excludeCount)
            throw new InvalidDataException("保存データの履歴が、除外する個数より多くなっています。");

        _items = items;
        _random = random;
        _excludeCount = excludeCount;
        _pool = StateCodec.ArrangeAtEnd([.. recent.Reverse()], items.Count); // 最も古いものが末尾
        _recentCount = recent.Length;
    }

    public int Next()
    {
        int picked = _random.Next(_pool.Length - _recentCount);
        int index = _pool[picked];
        if (_excludeCount == 0)
            return _items[index];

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
        _pool[slot] = index;
        return _items[index];
    }

    /// <summary>直近に返した曲を、古い順に保存する。</summary>
    public int[] SaveState()
    {
        var recent = new int[_recentCount];
        for (int i = 0; i < recent.Length; i++)
            recent[i] = _pool[_pool.Length - 1 - (_oldest + i) % _recentCount];
        return recent;
    }
}
