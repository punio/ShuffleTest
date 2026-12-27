using ShuffleTest.Artist;
using ShuffleTest.Library;

namespace ShuffleTest.Seed;

/// <summary>
/// 再起動のたびに乱数のシードが同じになる環境を想定した実験。
/// 時計がない、時計がリセットされる、起動からの経過時間しか使えない、といった機器で起こり得る。
/// </summary>
public static class SeedExperiment
{
    private const int Draws = 100_000;
    private const int Trials = 5;
    private const int BaseSeed = 12345;
    private const int FewSeedCount = 10; // 「シードが数種類しかない」場合の種類
    private static readonly int[] RebootIntervals = [30, 37]; // 何回ごとに再起動するか

    /// <summary>再起動したときのシードの決め方。</summary>
    private enum SeedSource
    {
        /// <summary>毎回違うシード（OS やハードウェアの乱数が使える環境）</summary>
        Different,

        /// <summary>毎回同じシード</summary>
        Same,

        /// <summary>数種類のうちのどれか（起動からの経過時間が、毎回わずかにずれる場合など）</summary>
        Few,

        /// <summary>起動直後に次回用のシードを作って保存しておき、次の起動で使う</summary>
        Saved,
    }

    private static readonly (string Header, SeedSource Source, bool SaveState)[] Conditions =
    [
        ("毎回違うシード", SeedSource.Different, true),
        ("同じシード", SeedSource.Same, true),
        ($"{FewSeedCount}種類のシード", SeedSource.Few, true),
        ("次のシードも保存", SeedSource.Saved, true),
        ("状態なし・同じシード", SeedSource.Same, false),
        ("状態なし・次のシードを保存", SeedSource.Saved, false),
    ];

    public static void Run()
    {
        int[] artists = [.. ArtistExperiment.SongsPerArtist.SelectMany((count, artist) => Enumerable.Repeat(artist, count))];
        IReadOnlyList<int> items = Array.AsReadOnly(Enumerable.Range(0, artists.Length).ToArray());
        IReadOnlyList<Candidate> candidates =
        [
            .. ArtistCandidates.Create(artists),
            ExtraLibraryCandidates.FewerRepeats.Base,
            ExtraLibraryCandidates.Miller.Base,
        ];

        Console.WriteLine($"再起動とシードの実験：数列 0～{items.Count - 1} / 取得 {Draws:N0} 回 × {Trials} 試行 / 基本の実験と同じ減点");
        Console.WriteLine("「状態なし」以外は、方式の状態を保存して再開する");

        foreach (int interval in RebootIntervals)
        {
            var rows = candidates.AsParallel().AsOrdered().Select(candidate => (
                candidate.Name,
                Scores: Conditions.Select(condition => Enumerable.Range(0, Trials).Average(trial =>
                    Score(candidate, items, condition.Source, condition.SaveState, interval, BaseSeed + trial))).ToArray())).ToList();

            Console.WriteLine();
            Console.WriteLine($"■ {interval} 回ごとに再起動");
            ConsoleTable.Print(
                ["名前", .. Conditions.Select(c => c.Header)],
                rows.OrderByDescending(r => r.Scores[0]).Select(r => (string[])
                    [r.Name, .. r.Scores.Select(score => $"{score:F2}")]));
        }
    }

    private static double Score(
        Candidate candidate, IReadOnlyList<int> items, SeedSource source, bool saveState, int interval, int trialSeed)
    {
        var seeds = new Random(trialSeed);
        int sameSeed = seeds.Next();
        int[] fewSeeds = [.. Enumerable.Range(0, FewSeedCount).Select(_ => seeds.Next())];
        int savedSeed = sameSeed; // 最初の起動だけは、機器が用意したシードを使う

        var outputs = new int[Draws];
        IShufflePlayer? player = null;
        for (int i = 0; i < outputs.Length; i++)
        {
            if (i % interval == 0)
            {
                int[]? state = saveState ? player?.SaveState() : null;
                var random = new Random(source switch
                {
                    SeedSource.Different => seeds.Next(),
                    SeedSource.Same => sameSeed,
                    SeedSource.Few => fewSeeds[seeds.Next(FewSeedCount)],
                    SeedSource.Saved => savedSeed,
                    _ => throw new ArgumentOutOfRangeException(nameof(source)),
                });
                if (source == SeedSource.Saved)
                    savedSeed = random.Next(); // 再生を始める前に、次回用を作って保存する
                player = candidate.Create(items, random, state);
            }
            outputs[i] = player!.Next();
        }
        return Scorer.Evaluate(outputs, items.Count).Score;
    }
}
