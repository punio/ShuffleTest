namespace ShuffleTest;

/// <summary>減点の強さと基準。調整するときはここを変え、PARAMETERS.md も更新する。</summary>
public static class ScoringRules
{
    public const double MaxScore = 100;

    /// <summary>連続：同じ数値が続いた割合 1% につき 10 点。</summary>
    public const double ConsecutiveWeight = 1000;

    /// <summary>近接：近さで重み付けした再登場の割合 1% につき 1 点。</summary>
    public const double NearWeight = 100;

    /// <summary>偏り：出現回数のばらつき（変動係数）1% につき 1 点。</summary>
    public const double BiasWeight = 100;

    /// <summary>放置：長く出てこない状態の数値が、平均して全体の 1% あるごとに 1 点。</summary>
    public const double NeglectWeight = 100;

    /// <summary>放置とみなす回数。これを超えて出てこないと減点。個数の 1.5 倍（100 個なら 150 回）。</summary>
    public static int NeglectThreshold(int itemCount) => itemCount * 3 / 2;

    /// <summary>既視感：直近の並びと似た並びが過去にあった割合 1% につき 1 点。</summary>
    public const double DejaVuWeight = 100;

    /// <summary>既視感：過去の並びで、直近 3 個がこの個数の範囲に固まっていれば「似ている」とみなす（順不同）。</summary>
    public const int DejaVuSpan = 5;

    /// <summary>既視感：さかのぼる回数。個数の 10 倍（100 個なら 1,000 回）。</summary>
    public static int DejaVuLookback(int itemCount) => itemCount * 10;

    /// <summary>"また？"と感じる間隔の上限。全体の 20%（100 個なら 20 回以内）。</summary>
    public static int NearWindow(int itemCount) => Math.Max(1, itemCount / 5);
}

/// <param name="ConsecutivePenalty">同じ数値が続いたことによる減点</param>
/// <param name="NearPenalty">近い間隔で再登場したことによる減点</param>
/// <param name="BiasPenalty">出現回数の偏りによる減点</param>
/// <param name="DejaVuPenalty">似た並びが過去にあったことによる減点</param>
/// <param name="NeglectPenalty">長く出てこない数値があることによる減点</param>
/// <param name="LongestWait">参考：同じ数値が出なかった最長の回数</param>
/// <param name="Predictability">参考：直前の数値から次を当てられる割合 (0～1)</param>
public sealed record ScoreResult(
    double ConsecutivePenalty,
    double NearPenalty,
    double BiasPenalty,
    double DejaVuPenalty,
    double NeglectPenalty,
    int LongestWait,
    double Predictability)
{
    public double Score =>
        Math.Max(0, ScoringRules.MaxScore
            - ConsecutivePenalty - NearPenalty - BiasPenalty - DejaVuPenalty - NeglectPenalty);
}

/// <summary>曲が数列に含まれていた期間。Start 回目（0 始まり）から End 回目の直前まで。</summary>
public readonly record struct SongPeriod(int Start, int End);

public static class Scorer
{
    /// <param name="outputs">返ってきた数値の列。各値は 0 以上 itemCount 未満。</param>
    public static ScoreResult Evaluate(ReadOnlySpan<int> outputs, int itemCount)
    {
        var periods = new SongPeriod[itemCount];
        Array.Fill(periods, new SongPeriod(0, outputs.Length));
        return Evaluate(outputs, itemCount, periods);
    }

    /// <summary>途中で曲が入れ替わる場合の採点。</summary>
    /// <param name="outputs">返ってきた曲の番号の列。番号は periods の添字</param>
    /// <param name="itemCount">同時に含まれる曲数（常に一定であること）</param>
    /// <param name="periods">曲ごとの、数列に含まれていた期間</param>
    public static ScoreResult Evaluate(ReadOnlySpan<int> outputs, int itemCount, IReadOnlyList<SongPeriod> periods)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(itemCount, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(outputs.Length, 2);

        int window = ScoringRules.NearWindow(itemCount);
        var counts = new int[periods.Count];
        int[] lastSeen = [.. periods.Select(p => p.Start - 1)]; // まだ出ていない曲は、加わった時点から待ちを数える

        int consecutive = 0;
        double near = 0;
        int longestWait = 0;
        int neglectThreshold = ScoringRules.NeglectThreshold(itemCount);
        long neglected = 0; // 放置とみなす回数を超えた分の合計

        for (int i = 0; i < outputs.Length; i++)
        {
            int value = outputs[i];
            if ((uint)value >= (uint)periods.Count || i < periods[value].Start || i >= periods[value].End)
                throw new InvalidOperationException($"{i + 1} 回目に、渡した数列にない値 {value} が返されました。");

            int gap = i - lastSeen[value];
            if (counts[value] > 0)
            {
                if (gap == 1)
                    consecutive++;
                else if (gap <= window)
                    near += (double)(window + 1 - gap) / window; // 近いほど重い（間隔 2 でほぼ 1、上限で 1/window）
            }

            AddWait(gap - 1);
            lastSeen[value] = i;
            counts[value]++;
        }

        for (int song = 0; song < periods.Count; song++)
            AddWait(periods[song].End - 1 - lastSeen[song]); // 最後まで出てこないままの分

        double pairs = outputs.Length - 1;
        return new ScoreResult(
            ScoringRules.ConsecutiveWeight * consecutive / pairs,
            ScoringRules.NearWeight * near / pairs,
            ScoringRules.BiasWeight * Bias(counts, periods, itemCount),
            ScoringRules.DejaVuWeight * DejaVu(outputs, itemCount, periods.Count),
            ScoringRules.NeglectWeight * neglected / ((double)outputs.Length * itemCount),
            longestWait,
            MostCommonNextCount(outputs, periods.Count) / pairs);

        void AddWait(int wait)
        {
            longestWait = Math.Max(longestWait, wait);
            neglected += Math.Max(0, wait - neglectThreshold);
        }
    }

    /// <summary>
    /// 出現回数の変動係数（標準偏差 ÷ 平均）。期待する回数は、含まれていた期間に比例する。
    /// 偏りのない乱数でも試行回数が有限なら多少ばらつくので、その分は差し引く。
    /// </summary>
    private static double Bias(int[] counts, IReadOnlyList<SongPeriod> periods, int itemCount)
    {
        double squaredError = 0, squaredExpected = 0, noise = 0;
        for (int song = 0; song < counts.Length; song++)
        {
            double expected = (double)(periods[song].End - periods[song].Start) / itemCount;
            squaredError += (counts[song] - expected) * (counts[song] - expected);
            squaredExpected += expected * expected;
            noise += expected * (1 - 1.0 / itemCount);
        }
        return Math.Sqrt(Math.Max(0, (squaredError - noise) / squaredExpected));
    }

    /// <summary>
    /// 直近 3 個の組が、過去の狭い範囲に固まって出ていた割合。
    /// 乱数でも偶然に一致する分は差し引き、「すべて一致」が 1 になるよう補正する。
    /// </summary>
    private static double DejaVu(ReadOnlySpan<int> outputs, int itemCount, int songCount)
    {
        if (itemCount < 3 || outputs.Length < 3)
            return 0;

        int lookback = ScoringRules.DejaVuLookback(itemCount);
        var previous = new int[outputs.Length]; // 同じ値が前回出た位置
        var lastSeen = new int[songCount];
        Array.Fill(lastSeen, -1);

        int hits = 0;
        for (int i = 0; i < outputs.Length; i++)
        {
            int value = outputs[i];
            previous[i] = lastSeen[value];
            lastSeen[value] = i;
            if (i >= 2 && AppearedBefore(outputs, previous, i, Math.Max(0, i - lookback)))
                hits++;
        }

        // 3 個が範囲内に収まる位置の選び方 × 並び順 6 通り × さかのぼる回数 ÷ 3 個の組の総数
        double span = ScoringRules.DejaVuSpan;
        double expectedMatches = (span - 1) * (span - 2) / 2 * 6 * lookback
            / ((double)itemCount * (itemCount - 1) * (itemCount - 2));
        double chance = 1 - Math.Exp(-expectedMatches);
        double rate = (double)hits / (outputs.Length - 2);
        return Math.Max(0, (rate - chance) / (1 - chance));
    }

    private static bool AppearedBefore(ReadOnlySpan<int> outputs, int[] previous, int i, int oldest)
    {
        int a = outputs[i], b = outputs[i - 1], c = outputs[i - 2];
        if (a == b || b == c || a == c)
            return false; // 同じ数値を含む組は「連続」「近接」で減点済み

        int newest = i - 3; // 直近 3 個自身とは重ねない
        int reach = ScoringRules.DejaVuSpan - 1;
        for (int p = previous[i]; p >= oldest; p = previous[p])
        {
            if (p > newest)
                continue;

            // p を含む DejaVuSpan 個の範囲を 1 つずつずらし、b と c が両方あるか調べる
            for (int start = Math.Max(oldest, p - reach); start <= p; start++)
            {
                int length = Math.Min(newest, start + reach) - start + 1;
                var range = outputs.Slice(start, length);
                if (range.Contains(b) && range.Contains(c))
                    return true;
            }
        }
        return false;
    }

    /// <summary>「直前がこの値なら次はこれ」と、最も多い組み合わせを答え続けたときの正解数。</summary>
    private static double MostCommonNextCount(ReadOnlySpan<int> outputs, int songCount)
    {
        // （直前, 次）の組を並べ替え、同じ組が続く長さを数える
        var pairs = new long[outputs.Length - 1];
        for (int i = 0; i < pairs.Length; i++)
            pairs[i] = (long)outputs[i] * songCount + outputs[i + 1];
        Array.Sort(pairs);

        var most = new int[songCount];
        int run = 0;
        for (int i = 0; i < pairs.Length; i++)
        {
            run = i > 0 && pairs[i] == pairs[i - 1] ? run + 1 : 1;
            long from = pairs[i] / songCount;
            most[from] = Math.Max(most[from], run);
        }
        return most.Sum();
    }
}
