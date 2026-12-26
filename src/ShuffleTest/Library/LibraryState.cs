using System.Buffers.Binary;

namespace ShuffleTest.Library;

/// <summary>曲の増減に対応した保存データ。曲を位置ではなく固有の ID で表す。</summary>
/// <param name="Ids">曲の ID。並びの意味は方式ごとに異なる</param>
/// <param name="Values">ID 以外に必要な、0 以上の整数の列</param>
public sealed record LibraryState(Guid[] Ids, int[] Values)
{
    private const int IdSize = 16;

    /// <summary>ID の個数（4 バイト）、ID（各 16 バイト）、<see cref="StateCodec"/> 形式の Values の順に並べる。何もなければ 0 バイト。</summary>
    public byte[] Encode()
    {
        if (Ids.Length == 0 && Values.Length == 0)
            return [];

        byte[] values = StateCodec.Encode(Values);
        var data = new byte[4 + Ids.Length * IdSize + values.Length];
        BinaryPrimitives.WriteInt32LittleEndian(data, Ids.Length);
        for (int i = 0; i < Ids.Length; i++)
            Ids[i].TryWriteBytes(data.AsSpan(4 + i * IdSize));
        values.CopyTo(data, 4 + Ids.Length * IdSize);
        return data;
    }

    public static LibraryState Decode(byte[] data)
    {
        if (data.Length == 0)
            return new([], []);

        int count = data.Length < 4 ? -1 : BinaryPrimitives.ReadInt32LittleEndian(data);
        if (count < 0 || count > (data.Length - 4) / IdSize)
            throw new InvalidDataException("保存データの形式が正しくありません。");

        var ids = new Guid[count];
        for (int i = 0; i < count; i++)
            ids[i] = new Guid(data.AsSpan(4 + i * IdSize, IdSize));
        return new(ids, StateCodec.Decode(data[(4 + count * IdSize)..]));
    }
}
