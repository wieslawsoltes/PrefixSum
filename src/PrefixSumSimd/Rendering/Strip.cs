namespace PrefixSumSimd.Rendering;

/// <summary>
/// Represents a strip of contiguous columns along a scan line.
/// </summary>
public readonly struct Strip
{
    public readonly ushort X;
    public readonly ushort Y;
    public readonly ushort WidthPixels;
    public readonly int AlphaOffset;
    public readonly bool FillGap;

    public Strip(ushort x, ushort y, ushort widthPixels, int alphaOffset, bool fillGap)
    {
        X = x;
        Y = y;
        WidthPixels = widthPixels;
        AlphaOffset = alphaOffset;
        FillGap = fillGap;
    }

    public int AlphaLength => WidthPixels;

    public static Strip Create(int x, int y, int width, int alphaOffset, bool fillGap)
    {
        return new Strip(
            (ushort)Math.Clamp(x, ushort.MinValue, ushort.MaxValue),
            (ushort)Math.Clamp(y, ushort.MinValue, ushort.MaxValue),
            (ushort)Math.Clamp(width, 0, ushort.MaxValue),
            alphaOffset,
            fillGap);
    }
}
