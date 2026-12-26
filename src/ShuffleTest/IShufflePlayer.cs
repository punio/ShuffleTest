namespace ShuffleTest;

/// <summary>シャッフル再生の実装。呼ばれるたびに次の数値（曲）を返す。</summary>
public interface IShufflePlayer
{
    int Next();
}

/// <summary>実験対象。</summary>
/// <param name="Name">結果に表示する名前</param>
/// <param name="Create">数列と乱数を受け取り、プレイヤーを作る。乱数は再現性のため、必ず渡されたものを使う。</param>
public sealed record Candidate(string Name, Func<IReadOnlyList<int>, Random, IShufflePlayer> Create);
