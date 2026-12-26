namespace ShuffleTest.Library;

/// <param name="Score">採点結果</param>
/// <param name="AverageFirstWait">追加された曲が初めて流れるまでの平均回数</param>
/// <param name="LongestFirstWait">同じく最長の回数（流れる前に削除された曲や、最後まで流れなかった曲の待ちも含む）</param>
public sealed record LibraryResult(ScoreResult Score, double AverageFirstWait, int LongestFirstWait);

/// <summary>中断中に曲が増減する実験。</summary>
public static class LibraryMeter
{
    private sealed record Song(int Number, Guid Id);

    /// <summary>
    /// interval 回ごとに、保存 → 曲の入れ替え（changes 曲を削除し、同じ数を追加）→ 再開を繰り返して採点する。
    /// </summary>
    /// <param name="keepState">false なら、保存データを使わず毎回最初から始める（増減に対応していない場合の比較用）</param>
    public static LibraryResult Run(
        LibraryCandidate candidate, int itemCount, int draws, int interval, int changes, int seed, bool keepState)
    {
        var random = new Random(seed); // 曲の入れ替えと、プレイヤーに渡す乱数のシードに使う
        var periods = new List<SongPeriod>();
        var songs = new List<Song>();
        for (int i = 0; i < itemCount; i++)
            AddSong(0);

        var outputs = new int[draws];
        var player = Create(null);
        for (int i = 0; i < draws; i++)
        {
            if (i > 0 && i % interval == 0)
            {
                byte[] saved = candidate.ToLibraryState(player.SaveState(), Ids()).Encode();
                for (int c = 0; c < changes; c++)
                {
                    int removed = random.Next(songs.Count);
                    periods[songs[removed].Number] = periods[songs[removed].Number] with { End = i };
                    songs.RemoveAt(removed);
                }
                for (int c = 0; c < changes; c++)
                    AddSong(i);
                player = Create(keepState ? saved : null);
            }
            outputs[i] = player.Next();
        }

        var firstWaits = FirstWaits(outputs, periods, itemCount);
        return new LibraryResult(
            Scorer.Evaluate(outputs, itemCount, periods),
            firstWaits.Where(w => w.Played).Average(w => w.Wait),
            firstWaits.Max(w => w.Wait));

        void AddSong(int start)
        {
            var id = new byte[16];
            random.NextBytes(id);
            songs.Add(new Song(periods.Count, new Guid(id)));
            periods.Add(new SongPeriod(start, draws));
        }

        Guid[] Ids() => [.. songs.Select(s => s.Id)];

        IShufflePlayer Create(byte[]? saved)
        {
            var playerRandom = new Random(random.Next());
            int[]? state = saved is null
                ? null
                : candidate.ToPlayerState(LibraryState.Decode(saved), Ids(), playerRandom);
            return candidate.Base.Create([.. songs.Select(s => s.Number)], playerRandom, state);
        }
    }

    /// <summary>途中で追加された曲ごとの、初めて流れるまでの回数。</summary>
    private static List<(int Wait, bool Played)> FirstWaits(int[] outputs, List<SongPeriod> periods, int initialCount)
    {
        var first = new int[periods.Count];
        Array.Fill(first, -1);
        for (int i = 0; i < outputs.Length; i++)
        {
            if (first[outputs[i]] < 0)
                first[outputs[i]] = i;
        }
        return [.. Enumerable.Range(initialCount, periods.Count - initialCount).Select(n =>
            first[n] >= 0
                ? (first[n] - periods[n].Start + 1, true)
                : (periods[n].End - periods[n].Start, false))];
    }
}
