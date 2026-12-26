namespace ShuffleTest.Artist;

/// <summary>
/// アーティストごとの曲をほぼ等間隔に散らした並びを作って順に返し、使い切ったら作り直す。
/// Martin Fiedler 氏の記事や Spotify のブログで知られる考え方を、簡単な形で実装したもの。
/// </summary>
public sealed class ArtistSpreadPlayer : IShufflePlayer
{
    /// <summary>等間隔の位置からずらす幅。間隔に対する割合で、前後にこの半分ずつ。</summary>
    public const double Jitter = 0.3;

    private readonly IReadOnlyList<int> _items;
    private readonly Random _random;
    private readonly int[][] _songsByArtist; // アーティストごとの、_items での位置
    private int[] _order;
    private int _index;

    /// <param name="artists">items と同じ並びの、アーティストの番号</param>
    public ArtistSpreadPlayer(IReadOnlyList<int> items, IReadOnlyList<int> artists, Random random, int[]? state = null)
    {
        _items = items;
        _random = random;
        _songsByArtist = [.. Enumerable.Range(0, items.Count).GroupBy(i => artists[i]).Select(g => g.ToArray())];
        _order = state ?? [];
        if (_order.Any(i => (uint)i >= (uint)items.Count) || _order.Distinct().Count() != _order.Length)
            throw new InvalidDataException("保存データが数列と合いません。");
    }

    public int Next()
    {
        if (_index == _order.Length)
        {
            _order = Arrange();
            _index = 0;
        }
        return _items[_order[_index++]];
    }

    /// <summary>まだ返していない曲を、再生する順に保存する。</summary>
    public int[] SaveState() => _order[_index..];

    private int[] Arrange()
    {
        var placed = new List<(double Position, int Song)>(_items.Count);
        foreach (int[] songs in _songsByArtist)
        {
            _random.Shuffle(songs);
            double interval = 1.0 / songs.Length;
            double offset = _random.NextDouble() * interval; // 先頭の位置もアーティストごとにずらす
            for (int i = 0; i < songs.Length; i++)
                placed.Add((offset + interval * (i + Jitter * (_random.NextDouble() - 0.5)), songs[i]));
        }
        return [.. placed.OrderBy(x => x.Position).Select(x => x.Song)];
    }
}
