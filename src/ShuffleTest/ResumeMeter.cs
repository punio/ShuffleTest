namespace ShuffleTest;

/// <summary>中断・再開の実験。</summary>
public static class ResumeMeter
{
    /// <summary>
    /// interval 回ごとに、状態の保存 → プレイヤーの破棄 → 新しい乱数での再開を繰り返しながら outputs を埋める。
    /// </summary>
    public static void Fill(Span<int> outputs, Candidate candidate, IReadOnlyList<int> items, int seed, int interval)
    {
        var seeds = new Random(seed); // 連続したシードは似た乱数になり得るので、シード自体も乱数で決める
        var player = candidate.Create(items, new Random(seeds.Next()));
        for (int i = 0; i < outputs.Length; i++)
        {
            if (i > 0 && i % interval == 0)
            {
                byte[] saved = StateCodec.Encode(player.SaveState());
                player = candidate.Create(items, new Random(seeds.Next()), StateCodec.Decode(saved));
            }
            outputs[i] = player.Next();
        }
    }

    /// <summary>保存データの最大サイズ（バイト）。中断する時点で変わるので、しばらく再生した後の複数の時点で測る。</summary>
    public static int MaxStateSize(Candidate candidate, int itemCount, int seed)
    {
        const int Samples = 20;
        var player = candidate.Create(Enumerable.Range(0, itemCount).ToArray(), new Random(seed));
        for (int i = 0; i < itemCount * 3; i++)
            player.Next();

        int max = 0;
        int step = Math.Max(1, itemCount / Samples);
        for (int i = 0; i < itemCount; i++)
        {
            player.Next();
            if (i % step == 0)
                max = Math.Max(max, StateCodec.Encode(player.SaveState()).Length);
        }
        return max;
    }
}
