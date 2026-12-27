namespace ShuffleTest.Published;

/// <summary>
/// 並べ替えの候補を複数作り、最近返したものが前の方に来ない、最も「新鮮な」並びを選んで順に返す。
/// Spotify の Fewer Repeats の公開説明をもとにした簡易版。候補の数と減点の式は公開情報から確認できず、独自に決めた。
/// </summary>
public sealed class FreshestShufflePlayer : IShufflePlayer
{
    private readonly IReadOnlyList<int> _items;
    private readonly Random _random;
    private readonly int _candidateCount;
    private readonly int[] _recency; // 直前の並びで何番目に返したか。大きいほど最近
    private readonly int[] _order;   // _items での位置を、再生する順に並べたもの
    private readonly int[] _working; // 候補を作る作業領域
    private int _index;
    private bool _hasHistory;

    public FreshestShufflePlayer(IReadOnlyList<int> items, Random random, int candidateCount, int[]? state = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(candidateCount, 1);
        _items = items;
        _random = random;
        _candidateCount = candidateCount;
        _recency = new int[items.Count];
        _working = [.. Enumerable.Range(0, items.Count)];
        if (state is null or [])
        {
            _order = [.. _working];
            _index = items.Count; // 最初の Next() で並べ替える
            return;
        }

        if (state.Length != items.Count + 1 || state[0] < 0 || state[0] > items.Count
            || !state.Skip(1).Order().SequenceEqual(_working))
            throw new InvalidDataException("保存データが数列と合いません。");
        _index = state[0];
        _order = state[1..];
        _hasHistory = true;
    }

    public int Next()
    {
        if (_index == _order.Length)
        {
            Reshuffle();
            _index = 0;
        }
        return _items[_order[_index++]];
    }

    /// <summary>
    /// 次が何番目かと、いまの並び全体を保存する。返し終えた分も、次の並びを選ぶときの履歴として必要になる。
    /// まだ何も返していなければ空。
    /// </summary>
    public int[] SaveState() => _hasHistory ? [_index, .. _order] : [];

    private void Reshuffle()
    {
        for (int i = 0; i < _order.Length; i++)
            _recency[_order[i]] = i;

        long bestPenalty = long.MaxValue;
        for (int c = 0; c < (_hasHistory ? _candidateCount : 1); c++)
        {
            _random.Shuffle(_working);
            long penalty = Penalty(_working);
            if (penalty < bestPenalty)
            {
                bestPenalty = penalty;
                _working.CopyTo(_order, 0);
            }
        }
        _hasHistory = true;
    }

    /// <summary>最近返したものほど、また前の方にあるほど、大きく減点する。</summary>
    private long Penalty(int[] order)
    {
        long penalty = 0;
        for (int i = 0; i < order.Length; i++)
            penalty += (long)_recency[order[i]] * (order.Length - i);
        return penalty;
    }
}
