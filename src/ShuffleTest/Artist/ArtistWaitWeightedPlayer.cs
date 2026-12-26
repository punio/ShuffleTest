namespace ShuffleTest.Artist;

/// <summary>
/// 「待つほど優先」に、同じアーティストを続けにくくする係数を掛けたもの。
/// 係数は、直前と同じアーティストなら 0 で、均等に並べたときの間隔（全曲数 ÷ そのアーティストの曲数）に
/// 近づくほど大きくなり、間隔に達すると 1 になる。
/// </summary>
public sealed class ArtistWaitWeightedPlayer : IShufflePlayer
{
    private readonly IReadOnlyList<int> _items;
    private readonly int[] _artists;
    private readonly double[] _intervals; // アーティストごとの、均等に並べたときの間隔
    private readonly long[] _songLastPlayed;
    private readonly long[] _artistLastPlayed;
    private readonly double[] _weights;
    private readonly int _excludeCount;
    private readonly double _artistPower;
    private readonly Random _random;
    private long _now;

    /// <param name="artists">items と同じ並びの、アーティストの番号</param>
    /// <param name="artistPower">アーティストの係数を何乗するか。大きいほど等間隔に近づく</param>
    public ArtistWaitWeightedPlayer(
        IReadOnlyList<int> items, IReadOnlyList<int> artists, Random random,
        int excludeCount, double artistPower, int[]? state = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(excludeCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(excludeCount, items.Count);
        if (state is not null
            && (state.Length != items.Count || state.Min() < 1 || state.Max() <= excludeCount))
            throw new InvalidDataException("保存データが数列と合いません。");

        _items = items;
        _artists = [.. artists];
        _random = random;
        _excludeCount = excludeCount;
        _artistPower = artistPower;
        _weights = new double[items.Count];
        _songLastPlayed = new long[items.Count];
        _artistLastPlayed = new long[_artists.Max() + 1];
        _intervals = new double[_artistLastPlayed.Length];
        Array.Fill(_artistLastPlayed, long.MinValue / 2);
        for (int i = 0; i < items.Count; i++)
        {
            _songLastPlayed[i] = -(state?[i] ?? items.Count);
            // アーティストの待ちは、その曲の中で最も最近のものと同じなので、保存しなくても復元できる
            _artistLastPlayed[_artists[i]] = Math.Max(_artistLastPlayed[_artists[i]], _songLastPlayed[i]);
            _intervals[_artists[i]]++;
        }
        for (int a = 0; a < _intervals.Length; a++)
            _intervals[a] = items.Count / Math.Max(1, _intervals[a]);
    }

    public int Next()
    {
        double total = FillWeights(useArtist: true);
        if (total <= 0)
            total = FillWeights(useArtist: false); // 選べるのが直前と同じアーティストの曲だけのとき

        double point = _random.NextDouble() * total;
        int picked = -1;
        for (int i = 0; i < _weights.Length; i++)
        {
            if (_weights[i] <= 0)
                continue;
            picked = i; // 誤差で point が残っても、最後の候補が選ばれる
            point -= _weights[i];
            if (point < 0)
                break;
        }

        _songLastPlayed[picked] = _now;
        _artistLastPlayed[_artists[picked]] = _now;
        _now++;
        return _items[picked];
    }

    /// <summary>曲ごとの待った回数を保存する。</summary>
    public int[] SaveState() => [.. _songLastPlayed.Select(last => (int)Math.Min(int.MaxValue, _now - last))];

    private double FillWeights(bool useArtist)
    {
        double total = 0;
        for (int i = 0; i < _weights.Length; i++)
        {
            double wait = Math.Max(0, _now - _songLastPlayed[i] - _excludeCount);
            double weight = wait * wait;
            if (useArtist && weight > 0)
                weight *= ArtistFactor(_artists[i]);
            total += _weights[i] = weight;
        }
        return total;
    }

    private double ArtistFactor(int artist)
    {
        double interval = _intervals[artist];
        double gap = _now - _artistLastPlayed[artist]; // 直前なら 1
        return gap >= interval ? 1 : Math.Pow((gap - 1) / (interval - 1), _artistPower);
    }
}
