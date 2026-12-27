// This file is a C# port of MillerShuffleAlgo_e (Miller Shuffle Algorithm, variant E).
//   Original: https://github.com/RondeSC/Miller_Shuffle_Algo (MillerShuffle.c, commit 8702c97)
//   Copyright 2022 Ronald R. Miller
// Changes: ported from C to C#, removed the static cache and the unused KEYCODE.
// License: see THIRD-PARTY-NOTICES.md
namespace ShuffleTest.Published;

/// <summary>
/// Miller Shuffle（変種 E）の C# 移植。並びの配列を持たず、番号から曲の位置を計算する。
/// </summary>
public static class MillerShuffle
{
    public const int MaxItemCount = 65536;

    /// <param name="index">シャッフル後の何番目か（0 以上 itemCount 未満）</param>
    /// <param name="shuffleId">並びを決める番号</param>
    /// <param name="itemCount">個数（1 以上 65536 以下）</param>
    /// <returns>元の数列での位置。同じ shuffleId なら、index ごとに必ず異なる</returns>
    public static uint Pick(uint index, uint shuffleId, uint itemCount)
    {
        const uint p1 = 41603, p2 = 40751, p3 = 98221;

        if (itemCount == 0)
            return 0;
        if (itemCount <= 2)
            return (shuffleId / (index / 2 + 1) + index) % itemCount;

        unchecked
        {
            shuffleId ^= 19 * (index / itemCount);
            uint si = (index + shuffleId % itemCount) % itemCount;

            uint r1 = shuffleId % p3;
            uint r2 = shuffleId % p1;
            uint r3 = shuffleId % p2;
            uint r4 = shuffleId % 461;
            uint half = itemCount / 2 + 1;
            uint rx = shuffleId / itemCount % itemCount + 1;
            uint rkey = shuffleId / itemCount / itemCount % itemCount + 1;

            // どの計算も、範囲内の値を重複なく並べ替えるだけなので、重ねても重複は生まれない
            if (si % 3 == 0)
                si = (si / 3 * p1 + r1) % ((itemCount + 2) / 3) * 3;
            if (si <= half)
                si = half - (si + r3) % (half + 1);
            if (si % 2 == 0)
                si = (si / 2 * p2 + r2) % ((itemCount + 1) / 2) * 2;
            if (si < half)
                si = (si * p3 + r3) % half;

            if ((si ^ rx) < itemCount)
                si ^= rx;
            si = (uint)(((ulong)si * p3 + r4) % itemCount);
            if ((si ^ rkey) < itemCount)
                si ^= rkey;

            return si;
        }
    }
}
