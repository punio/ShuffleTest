namespace ShuffleTest.Algorithms;

/// <summary>全体を Fisher–Yates で並べ替えて順に返し、使い切ったら並べ替え直す。</summary>
public sealed class FisherYatesPlayer : IShufflePlayer
{
    private readonly IReadOnlyList<int> _items;
    private readonly Random _random;
    private readonly int[] _order; // _items での位置を、再生する順に並べたもの
    private int _index;

    public FisherYatesPlayer(IReadOnlyList<int> items, Random random, int[]? state = null)
    {
        _items = items;
        _random = random;
        // 残りの曲を末尾に置いて続きから始める。残りがなければ、最初の Next() で並べ替える
        int[] remaining = state ?? [];
        _order = StateCodec.ArrangeAtEnd(remaining, items.Count);
        _index = _order.Length - remaining.Length;
    }

    public int Next()
    {
        if (_index == _order.Length)
        {
            Shuffle();
            _index = 0;
        }
        return _items[_order[_index++]];
    }

    /// <summary>まだ返していない曲を、再生する順に保存する。</summary>
    public int[] SaveState() => _order[_index..];

    private void Shuffle()
    {
        for (int i = _order.Length - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1); // 0～i（i 自身も含む）
            (_order[i], _order[j]) = (_order[j], _order[i]);
        }
    }
}
