using System.Diagnostics;

namespace ShuffleTest;

/// <param name="NanosecondsPerNext">Next() 1 回あたりの時間（複数回計測の中央値）</param>
/// <param name="AllocatedPerNext">Next() 1 回あたりに確保したメモリ（バイト、GC で回収される分も含む）</param>
/// <param name="CreateAllocated">プレイヤーの生成時に確保したメモリ（バイト）</param>
/// <param name="Retained">全回数の実行後もプレイヤーが保持しているメモリ（バイト、概算）</param>
public sealed record PerformanceResult(
    double NanosecondsPerNext,
    double AllocatedPerNext,
    long CreateAllocated,
    long Retained);

public static class PerformanceMeter
{
    private const int Rounds = 15;

    public static PerformanceResult Measure(Candidate candidate, IReadOnlyList<int> items, int draws, int seed)
    {
        Run(candidate.Create(items, new Random(seed)), draws); // ウォームアップ

        var times = new double[Rounds];
        for (int round = 0; round < Rounds; round++)
        {
            var player = candidate.Create(items, new Random(seed + round));
            long start = Stopwatch.GetTimestamp();
            Run(player, draws);
            times[round] = Stopwatch.GetElapsedTime(start).TotalNanoseconds / draws;
        }
        Array.Sort(times);

        var random = new Random(seed); // 乱数自体のメモリは含めない
        long heapBefore = GC.GetTotalMemory(forceFullCollection: true);
        long allocated0 = GC.GetAllocatedBytesForCurrentThread();
        var target = candidate.Create(items, random);
        long allocated1 = GC.GetAllocatedBytesForCurrentThread();
        Run(target, draws);
        long allocated2 = GC.GetAllocatedBytesForCurrentThread();
        long heapAfter = GC.GetTotalMemory(forceFullCollection: true);
        GC.KeepAlive(target);
        GC.KeepAlive(random);

        return new PerformanceResult(
            times[Rounds / 2],
            (double)(allocated2 - allocated1) / draws,
            allocated1 - allocated0,
            Math.Max(0, heapAfter - heapBefore));
    }

    private static int Run(IShufflePlayer player, int draws)
    {
        int sum = 0;
        for (int i = 0; i < draws; i++)
            sum = unchecked(sum + player.Next());
        return sum;
    }
}
