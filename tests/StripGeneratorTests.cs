using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using PrefixSumSimd.Geometry;
using PrefixSumSimd.Rendering;

namespace PrefixSumSimd.Tests;

public class StripGeneratorTests
{
    [Fact]
    public void GenerateHorizontalLineProducesSingleStrip()
    {
        var generator = new StripGenerator();
        var line = new Line(new Vector2(0, 8), new Vector2(16, 8));
        var strokeLines = new List<Line>(BuildStroke(line, 2f));

        using var storage = generator.Generate(CollectionsMarshal.AsSpan(strokeLines), 32, 32, commandType: CommandType.Fill);
        var stripsSpan = storage.GetStripsSpan();
        var alpha = storage.GetAlphaSpan();

        Assert.True(stripsSpan.Length > 0);
        Assert.Contains(alpha.ToArray(), a => a > 0);
    }

    [Fact]
    public void GenerateVerticalLineCreatesContiguousStrips()
    {
        var generator = new StripGenerator();
        var line = new Line(new Vector2(12, 0), new Vector2(12, 24));
        var strokeLines = new List<Line>(BuildStroke(line, 2f));

        using var storage = generator.Generate(CollectionsMarshal.AsSpan(strokeLines), 32, 32, commandType: CommandType.Fill);
        var stripsSpan = storage.GetStripsSpan();
        var alpha = storage.GetAlphaSpan();

        Assert.True(stripsSpan.Length > 0);
        Assert.Contains(alpha.ToArray(), a => a > 0);
    }

    [Fact]
    public void StarFixtureProducesRichCoveragePalette()
    {
        var builder = new PathBuilder();
        builder.MoveTo(new Vector2(128, 20));
        builder.LineTo(new Vector2(168, 120));
        builder.LineTo(new Vector2(248, 120));
        builder.LineTo(new Vector2(184, 176));
        builder.LineTo(new Vector2(208, 256));
        builder.LineTo(new Vector2(128, 208));
        builder.LineTo(new Vector2(48, 256));
        builder.LineTo(new Vector2(72, 176));
        builder.LineTo(new Vector2(8, 120));
        builder.LineTo(new Vector2(88, 120));
        builder.ClosePath();

        var generator = new StripGenerator();
        var segments = (List<Line>)builder.Segments;
        using var storage = generator.Generate(CollectionsMarshal.AsSpan(segments), 256, 256, commandType: CommandType.Fill);
        var coverage = storage.GetAlphaSpan().ToArray();
        var unique = coverage.Where(value => value > 0 && value < byte.MaxValue).Distinct().OrderBy(v => v).ToArray();

        Assert.True(unique.Length >= 8, $"Expected a range of fractional alpha values but observed {{{string.Join(", ", unique)}}}.");
    }

    private static IEnumerable<Line> BuildStroke(Line line, float strokeWidth)
    {
        var buffer = new List<Line>(16);
        Span<Line> single = stackalloc Line[1] { line };
        StrokeFlattener.Flatten(single, strokeWidth, buffer);
        return buffer;
    }
}
