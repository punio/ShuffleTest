namespace ShuffleTest;

/// <summary>減点の強さ。調整するときはここを変える。</summary>
public static class ScoringRules
{
    public const double MaxScore = 100;

    /// <summary>連続：同じ数値が続いた割合 1% につき 10 点。</summary>
    public const double ConsecutiveWeight = 1000;

    /// <summary>近接：近さで重み付けした再登場の割合 1% につき 1 点。</summary>
    public const double NearWeight = 100;

    /// <summary>偏り：出現回数のばらつき（変動係数）1% につき 1 点。</summary>
    public const double BiasWeight = 100;

    /// <summary>"また？"と感じる間隔の上限。全体の 20%（100 個なら 20 回以内）。</summary>
    public static int NearWindow(int itemCount) => Math.Max(1, itemCount / 5);
}

/// <param name="ConsecutivePenalty">同じ数値が続いたことによる減点</param>
/// <param name="NearPenalty">近い間隔で再登場したことによる減点</param>
/// <param name="BiasPenalty">出現回数の偏りによる減点</param>
/// <param name="LongestWait">参考：同じ数値が出なかった最長の回数</param>
/// <param name="Predictability">参考：直前の数値から次を当てられる割合 (0～1)</param>
public sealed record ScoreResult(
    double ConsecutivePenalty,
    double NearPenalty,
    double BiasPenalty,
    int LongestWait,
    double Predictability)
{
    public double Score =>
        Math.Max(0, ScoringRules.MaxScore - ConsecutivePenalty - NearPenalty - BiasPenalty);
}

public static class Scorer
{
    /// <param name="outputs">返ってきた数値の列。各値は 0 以上 itemCount 未満。</param>
    public static ScoreResult Evaluate(ReadOnlySpan<int> outputs, int itemCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(itemCount, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(outputs.Length, 2);

        int window = ScoringRules.NearWindow(itemCount);
        var counts = new int[itemCount];
        var lastSeen = new int[itemCount];
        Array.Fill(lastSeen, -1);
        var transitions = new int[itemCount, itemCount];

        int consecutive = 0;
        double near = 0;
        int longestWait = 0;

        for (int i = 0; i < outputs.Length; i++)
        {
            int value = outputs[i];
            if ((uint)value >= (uint)itemCount)
                throw new InvalidOperationException($"{i + 1} 回目に、渡した数列にない値 {value} が返されました。");

            int gap = i - lastSeen[value];
            if (lastSeen[value] >= 0)
            {
                if (gap == 1)
                    consecutive++;
                else if (gap <= window)
                    near += (double)(window + 1 - gap) / window; // 近いほど重い（間隔 2 でほぼ 1、上限で 1/window）
            }

            longestWait = Math.Max(longestWait, gap - 1);
            lastSeen[value] = i;
            counts[value]++;
            if (i > 0)
                transitions[outputs[i - 1], value]++;
        }

        foreach (int last in lastSeen)
            longestWait = Math.Max(longestWait, outputs.Length - 1 - last);

        double pairs = outputs.Length - 1;
        return new ScoreResult(
            ScoringRules.ConsecutiveWeight * consecutive / pairs,
            ScoringRules.NearWeight * near / pairs,
            ScoringRules.BiasWeight * Bias(counts, outputs.Length),
            longestWait,
            MostCommonNextCount(transitions) / pairs);
    }

    /// <summary>
    /// 出現回数の変動係数（標準偏差 ÷ 平均）。
    /// 偏りのない乱数でも試行回数が有限なら多少ばらつくので、その分は差し引く。
    /// </summary>
    private static double Bias(int[] counts, int total)
    {
        double mean = (double)total / counts.Length;
        double variance = counts.Average(c => (c - mean) * (c - mean));
        double observed = variance / (mean * mean);
        double expectedNoise = (counts.Length - 1) / (double)total;
        return Math.Sqrt(Math.Max(0, observed - expectedNoise));
    }

    /// <summary>「直前がこの値なら次はこれ」と、最も多い組み合わせを答え続けたときの正解数。</summary>
    private static double MostCommonNextCount(int[,] transitions)
    {
        int n = transitions.GetLength(0);
        double sum = 0;
        for (int from = 0; from < n; from++)
        {
            int max = 0;
            for (int to = 0; to < n; to++)
                max = Math.Max(max, transitions[from, to]);
            sum += max;
        }
        return sum;
    }
}
