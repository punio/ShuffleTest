namespace ShuffleTest.Algorithms;

/// <summary>毎回、全体からランダムに 1 つ選ぶ。履歴は見ない。</summary>
public sealed class RandomPickPlayer(IReadOnlyList<int> items, Random random) : IShufflePlayer
{
    public int Next() => items[random.Next(items.Count)];

    /// <summary>履歴を見ないので、保存するものはない。</summary>
    public int[] SaveState() => [];
}
