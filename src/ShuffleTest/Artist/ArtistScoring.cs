namespace ShuffleTest.Artist;

/// <summary>アーティストについての減点の強さと基準。曲についての減点は <see cref="ScoringRules"/> をそのまま使う。</summary>
public static class ArtistScoringRules
{
    /// <summary>アーティスト連続：同じアーティストの別の曲が続いた割合 1% につき 1 点。</summary>
    public const double ConsecutiveWeight = 100;

    /// <summary>アーティスト近接：近さで重み付けした再登場の割合 1% につき 1 点。</summary>
    public const double NearWeight = 100;

    /// <summary>
    /// "またこのアーティスト？"と感じる間隔の上限。均等に並べたときの間隔（全曲数 ÷ そのアーティストの曲数）の半分で、最大 10 回。
    /// 曲数の多いアーティストが頻繁に出るのは避けられないので、アーティストごとに変える。
    /// </summary>
    public static int NearWindow(int itemCount, int songsOfArtist) =>
        Math.Clamp(itemCount / songsOfArtist / 2, 1, 10);
}

/// <param name="Song">曲についての採点（従来と同じもの）</param>
/// <param name="ConsecutivePenalty">同じアーティストが続いたことによる減点</param>
/// <param name="NearPenalty">同じアーティストが近い間隔で再登場したことによる減点</param>
/// <param name="LongestRun">参考：同じアーティストが続いた最長の曲数</param>
/// <param name="GapVariation">
/// 参考：同じアーティストが再登場する間隔のばらつき（均等に並べたときの間隔を 1 とした標準偏差）。0 に近いほど機械的に等間隔
/// </param>
public sealed record ArtistScoreResult(
    ScoreResult Song, double ConsecutivePenalty, double NearPenalty, int LongestRun, double GapVariation)
{
    public double Score => Math.Max(0, Song.Score - ConsecutivePenalty - NearPenalty);
}

public static class ArtistScorer
{
    /// <param name="outputs">返ってきた曲の番号の列</param>
    /// <param name="artists">曲の番号ごとの、アーティストの番号</param>
    public static ArtistScoreResult Evaluate(ReadOnlySpan<int> outputs, IReadOnlyList<int> artists)
    {
        var periods = new SongPeriod[artists.Count];
        Array.Fill(periods, new SongPeriod(0, outputs.Length));
        return Evaluate(outputs, artists, artists.Count, periods);
    }

    /// <summary>途中で曲が入れ替わる場合の採点。アーティストごとの曲数は常に一定であること。</summary>
    /// <param name="outputs">返ってきた曲の番号の列</param>
    /// <param name="artists">曲の番号ごとの、アーティストの番号。先頭の itemCount 曲が最初の曲リスト</param>
    /// <param name="itemCount">同時に含まれる曲数</param>
    /// <param name="periods">曲ごとの、数列に含まれていた期間</param>
    public static ArtistScoreResult Evaluate(
        ReadOnlySpan<int> outputs, IReadOnlyList<int> artists, int itemCount, IReadOnlyList<SongPeriod> periods)
    {
        var song = Scorer.Evaluate(outputs, itemCount, periods);

        int artistCount = artists.Max() + 1;
        var songCounts = new int[artistCount];
        foreach (int artist in artists.Take(itemCount))
            songCounts[artist]++;
        int[] windows = [.. songCounts.Select(n => ArtistScoringRules.NearWindow(itemCount, Math.Max(1, n)))];

        var lastSeen = new int[artistCount];
        Array.Fill(lastSeen, -1);
        int consecutive = 0, run = 0, longestRun = 0;
        double near = 0;
        double gapSum = 0, gapSquaredSum = 0;
        int gapCount = 0;
        for (int i = 0; i < outputs.Length; i++)
        {
            int artist = artists[outputs[i]];
            int last = lastSeen[artist];
            lastSeen[artist] = i;

            int gap = i - last;
            run = last >= 0 && gap == 1 ? run + 1 : 1;
            longestRun = Math.Max(longestRun, run);

            if (last >= 0)
            {
                double relativeGap = (double)gap * songCounts[artist] / itemCount;
                gapSum += relativeGap;
                gapSquaredSum += relativeGap * relativeGap;
                gapCount++;
            }

            if (last < 0 || outputs[last] == outputs[i])
                continue; // 同じ曲の再登場は、曲の採点で減点済み
            if (gap == 1)
                consecutive++;
            else if (gap <= windows[artist])
                near += (double)(windows[artist] + 1 - gap) / windows[artist];
        }

        double pairs = outputs.Length - 1;
        double gapMean = gapSum / Math.Max(1, gapCount);
        return new ArtistScoreResult(
            song,
            ArtistScoringRules.ConsecutiveWeight * consecutive / pairs,
            ArtistScoringRules.NearWeight * near / pairs,
            longestRun,
            Math.Sqrt(Math.Max(0, gapSquaredSum / Math.Max(1, gapCount) - gapMean * gapMean)));
    }
}
