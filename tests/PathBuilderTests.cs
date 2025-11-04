using System.Numerics;
using PrefixSumSimd.Geometry;

namespace PrefixSumSimd.Tests;

public class PathBuilderTests
{
    [Fact]
    public void PathBuilderCreatesLines()
    {
        var builder = new PathBuilder();
        builder.MoveTo(new Vector2(0, 0));
        builder.LineTo(new Vector2(10, 0));
        builder.LineTo(new Vector2(10, 10));
        builder.ClosePath();

        var segments = builder.Segments;
        Assert.Equal(3, segments.Count);
        Assert.Equal(new Vector2(0, 0), segments[0].P0);
        Assert.Equal(new Vector2(10, 0), segments[0].P1);
        Assert.Equal(new Vector2(10, 0), segments[1].P0);
        Assert.Equal(new Vector2(10, 10), segments[1].P1);
        Assert.Equal(new Vector2(10, 10), segments[2].P0);
        Assert.Equal(new Vector2(0, 0), segments[2].P1);
    }
}
