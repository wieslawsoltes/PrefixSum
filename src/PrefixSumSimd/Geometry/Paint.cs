using System.Numerics;

namespace PrefixSumSimd.Geometry;

public readonly struct Paint
{
    public Paint(uint rgba)
    {
        Rgba = rgba;
    }

    public uint Rgba { get; }

    public Vector4 ToVector4()
    {
        return new Vector4(
            ((Rgba >> 0) & 0xFF) / 255f,
            ((Rgba >> 8) & 0xFF) / 255f,
            ((Rgba >> 16) & 0xFF) / 255f,
            ((Rgba >> 24) & 0xFF) / 255f);
    }
}
