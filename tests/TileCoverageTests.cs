using System.Linq;
using System.Numerics;
using PrefixSumSimd.Geometry;
using PrefixSumSimd.Rendering;
using PrefixSumSimd.Tiling;

namespace PrefixSumSimd.Tests;

public class TileCoverageTests
{
    [Fact]
    public void DiagonalLineProducesFractionalCoverage()
    {
        var line = new Line(new Vector2(0f, 0f), new Vector2(Tile.Width, Tile.Height));
        Span<byte> coverage = stackalloc byte[Tile.Width * Tile.Height];
        Span<float> carry = stackalloc float[Tile.Height];
        TileCoverageIntegrator.Compute(new ReadOnlySpan<Line>(new[] { line }), coverage, carry);

        var array = coverage.ToArray();
        Console.WriteLine(string.Join(", ", array));
        var unique = array.Distinct().OrderBy(v => v).ToArray();
        Assert.True(unique.Length > 2, $"Expected fractional coverage but found only {string.Join(", ", unique)}");
    }
}
