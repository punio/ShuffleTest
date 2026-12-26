namespace ShuffleTest.Algorithms;

/// <summary>全体を Fisher–Yates で並べ替えて順に返し、使い切ったら並べ替え直す。</summary>
public sealed class FisherYatesPlayer(IReadOnlyList<int> items, Random random) : IShufflePlayer
{
    private readonly int[] _order = [.. items];
    private int _index = items.Count; // 最初の Next() で並べ替える

    public int Next()
    {
        if (_index == _order.Length)
        {
            Shuffle();
            _index = 0;
        }
        return _order[_index++];
    }

    private void Shuffle()
    {
        for (int i = _order.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1); // 0～i（i 自身も含む）
            (_order[i], _order[j]) = (_order[j], _order[i]);
        }
    }
}
