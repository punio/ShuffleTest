namespace ShuffleTest.Published;

/// <summary>
/// Miller Shuffle で決まる並びを順に返し、使い切ったら番号を選び直す。
/// 曲の増減があった場合は、番号では表せない残りの並びを先に返し、そのあと番号を選び直す。
/// </summary>
public sealed class MillerShufflePlayer : IShufflePlayer
{
    private readonly IReadOnlyList<int> _items;
    private readonly Random _random;
    private int _shuffleId;
    private int _index;
    private readonly int[] _carried = []; // 曲の増減の前から引き継いだ、残りの曲（_items での位置）
    private int _carriedIndex;

    public MillerShufflePlayer(IReadOnlyList<int> items, Random random, int[]? state = null)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(items.Count, MillerShuffle.MaxItemCount);
        _items = items;
        _random = random;
        if (state is null)
        {
            _shuffleId = random.Next();
            return;
        }
        if (state is not [var shuffleId, var index, .. var carried] || shuffleId < 0 || index < 0 || index > items.Count
            || carried.Any(i => (uint)i >= (uint)items.Count) || carried.Distinct().Count() != carried.Length)
            throw new InvalidDataException("保存データが数列と合いません。");
        _shuffleId = shuffleId;
        _index = index;
        _carried = carried;
    }

    public int Next()
    {
        if (_carriedIndex < _carried.Length)
            return _items[_carried[_carriedIndex++]];

        if (_index == _items.Count)
        {
            _shuffleId = _random.Next();
            _index = 0;
        }
        return _items[(int)MillerShuffle.Pick((uint)_index++, (uint)_shuffleId, (uint)_items.Count)];
    }

    /// <summary>並びを決める番号と、次が何番目かだけを保存する。引き継いだ曲が残っていれば、それも続ける。</summary>
    public int[] SaveState() => [_shuffleId, _index, .. _carried.AsSpan(_carriedIndex)];
}
