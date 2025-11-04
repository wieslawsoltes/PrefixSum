using System.Runtime.CompilerServices;

namespace PrefixSumSimd.Tiling;

/// <summary>
/// A 4x4 tile in the sparse strip tiling stage.
/// </summary>
public readonly struct Tile : IComparable<Tile>
{
    public const ushort Width = 4;
    public const ushort Height = 4;

    private readonly ushort _x;
    private readonly ushort _y;
    private readonly uint _packedWindingLineIdx;

    public Tile(ushort x, ushort y, uint packedWindingLineIdx)
    {
        _x = x;
        _y = y;
        _packedWindingLineIdx = packedWindingLineIdx;
    }

    public ushort X => _x;
    public ushort Y => _y;

    public uint LineIndex => _packedWindingLineIdx & 0x7FFF_FFFFu;

    public bool Winding => (_packedWindingLineIdx & 0x8000_0000u) != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SameLocation(in Tile other) => _x == other._x && _y == other._y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SameRow(in Tile other) => _y == other._y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsImmediateLeftOf(in Tile other) => SameRow(other) && _x + 1 == other._x;

    public int CompareTo(Tile other)
    {
        var thisBits = ToBits();
        var otherBits = other.ToBits();
        return thisBits.CompareTo(otherBits);
    }

    private ulong ToBits() => ((ulong)_y << 48) | ((ulong)_x << 32) | _packedWindingLineIdx;

    public static Tile Create(ushort x, ushort y, uint lineIndex, bool winding)
    {
        uint packed = lineIndex & 0x7FFF_FFFFu;
        if (winding)
        {
            packed |= 0x8000_0000u;
        }

        return new Tile(x, y, packed);
    }
}
