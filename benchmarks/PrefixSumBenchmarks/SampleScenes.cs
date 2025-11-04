using System.Numerics;
using PrefixSumSimd.Geometry;

namespace PrefixSumBenchmarks;

internal static class SampleScenes
{
    public static Line[] CreateStarLines()
    {
        var builder = new PathBuilder();
        builder.MoveTo(new Vector2(128f, 20f));
        builder.LineTo(new Vector2(168f, 120f));
        builder.LineTo(new Vector2(248f, 120f));
        builder.LineTo(new Vector2(184f, 176f));
        builder.LineTo(new Vector2(208f, 256f));
        builder.LineTo(new Vector2(128f, 208f));
        builder.LineTo(new Vector2(48f, 256f));
        builder.LineTo(new Vector2(72f, 176f));
        builder.LineTo(new Vector2(8f, 120f));
        builder.LineTo(new Vector2(88f, 120f));
        builder.ClosePath();

        return builder.Segments.ToArray();
    }
}
