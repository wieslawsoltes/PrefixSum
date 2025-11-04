using System.Numerics;
using PrefixSumSimd.Rendering;
using PrefixSumSimd.Geometry;

namespace PrefixSumSimd.Tests;

public class CanvasTests
{
    [Fact]
    public void CanvasRecordsAndRendersLines()
    {
        using var renderer = new VectorRenderer();
        var canvas = new Canvas(64, 64);
        var pixmap = new Pixmap(64, 64);
        pixmap.Clear(0);

        var path = new PathBuilder();
        path.MoveTo(new Vector2(0, 10));
        path.LineTo(new Vector2(32, 10));
        path.LineTo(new Vector2(32, 20));
        path.LineTo(new Vector2(0, 20));
        path.ClosePath();
        canvas.FillPath(path);

        canvas.Render(renderer, pixmap, 0xFFFFFFFF);

        var data = pixmap.Data.ToArray();
        Assert.Contains(Enumerable.Range(0, data.Length / 4), i => data[i * 4 + 3] == 255);
    }
}
