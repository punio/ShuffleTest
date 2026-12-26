namespace ShuffleTest;

/// <summary>シャッフル再生の実装。呼ばれるたびに次の数値（曲）を返す。</summary>
public interface IShufflePlayer
{
    int Next();

    /// <summary>
    /// 続きから再開するのに必要な情報を返す。何も要らなければ空。
    /// 曲は値ではなく、渡された数列での位置で表す。再開時には同じ数列を渡すこと。
    /// 乱数の内部状態は含めない（再開後は新しい乱数で続ける）。
    /// </summary>
    int[] SaveState();
}

/// <summary>
/// プレイヤーを作る。
/// 乱数は再現性のため、必ず渡されたものを使う。
/// state が null なら最初から、そうでなければ <see cref="IShufflePlayer.SaveState"/> の続きから始める。
/// </summary>
public delegate IShufflePlayer PlayerFactory(IReadOnlyList<int> items, Random random, int[]? state = null);

/// <summary>実験対象。</summary>
/// <param name="Name">結果に表示する名前</param>
/// <param name="Create">プレイヤーを作る処理</param>
public sealed record Candidate(string Name, PlayerFactory Create);
