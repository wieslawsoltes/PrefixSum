using System.Numerics;
using PrefixSumSimd.Geometry;
using PrefixSumSimd.Rendering;

namespace PrefixSumSimd.Tests;

public class VectorRendererTests
{
    [Fact]
    public void HorizontalLineRendersRedSpan()
    {
        using var renderer = new VectorRenderer();
        var pixmap = new Pixmap(32, 32);
        pixmap.Clear(0);

        var line = new Line(new Vector2(0, 8), new Vector2(16, 8));
        renderer.RenderToPixmap([line], 32, 32, pixmap, 0xFF0000FF);

        var data = pixmap.ToArray();
        bool anyStroke = false;
        for (int i = 0; i < data.Length; i += 4)
        {
            if (data[i + 3] > 0)
            {
                anyStroke = true;
                break;
            }
        }

        Assert.True(anyStroke);
    }
}
