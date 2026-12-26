using System.Buffers.Binary;

namespace ShuffleTest;

/// <summary>
/// 保存する状態（0 以上の整数の列）とバイト列の変換。
/// 先頭 1 バイトが値 1 個のバイト数（1・2・4 のうち、最大値が収まる最小のもの）、続いて値が並ぶ。空の列は 0 バイト。
/// </summary>
public static class StateCodec
{
    public static byte[] Encode(int[] state)
    {
        if (state.Length == 0)
            return [];

        ArgumentOutOfRangeException.ThrowIfNegative(state.Min());
        int width = state.Max() switch
        {
            <= byte.MaxValue => 1,
            <= ushort.MaxValue => 2,
            _ => 4,
        };

        var data = new byte[1 + state.Length * width];
        data[0] = (byte)width;
        for (int i = 0; i < state.Length; i++)
        {
            var target = data.AsSpan(1 + i * width, width);
            switch (width)
            {
                case 1: target[0] = (byte)state[i]; break;
                case 2: BinaryPrimitives.WriteUInt16LittleEndian(target, (ushort)state[i]); break;
                default: BinaryPrimitives.WriteInt32LittleEndian(target, state[i]); break;
            }
        }
        return data;
    }

    public static int[] Decode(byte[] data)
    {
        if (data.Length == 0)
            return [];

        int width = data[0];
        if (width is not (1 or 2 or 4) || (data.Length - 1) % width != 0)
            throw new InvalidDataException("保存データの形式が正しくありません。");

        var state = new int[(data.Length - 1) / width];
        for (int i = 0; i < state.Length; i++)
        {
            var source = data.AsSpan(1 + i * width, width);
            state[i] = width switch
            {
                1 => source[0],
                2 => BinaryPrimitives.ReadUInt16LittleEndian(source),
                _ => BinaryPrimitives.ReadInt32LittleEndian(source),
            };
        }
        return state;
    }

    /// <summary>
    /// 保存されていた曲を末尾に置き、残りの曲を前に詰めた並びを作る。
    /// 末尾の並びは saved の順。範囲外や重複があれば、別の数列の保存データとみなして例外にする。
    /// </summary>
    internal static int[] ArrangeAtEnd(int[] saved, int itemCount)
    {
        var used = new bool[itemCount];
        foreach (int index in saved)
        {
            if ((uint)index >= (uint)itemCount || used[index])
                throw new InvalidDataException("保存データが数列と合いません。");
            used[index] = true;
        }
        return [.. Enumerable.Range(0, itemCount).Where(i => !used[i]), .. saved];
    }
}
