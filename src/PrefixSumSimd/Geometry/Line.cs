using System.Numerics;

namespace PrefixSumSimd.Geometry;

/// <summary>
/// Represents a line segment used during tiling.
/// </summary>
public readonly struct Line
{
    public readonly Vector2 P0;
    public readonly Vector2 P1;

    public Line(Vector2 p0, Vector2 p1)
    {
        P0 = p0;
        P1 = p1;
    }
}
