using System;
using PrefixSumSimd.Geometry;
using PrefixSumSimd.Rendering;
using PrefixSumSimd.Tiling;

var line = new Line(new System.Numerics.Vector2(0f,0f), new System.Numerics.Vector2(4f,4f));
Span<byte> cov = stackalloc byte[Tile.Width * Tile.Height];
Span<float> carry = stackalloc float[Tile.Height];
TileCoverageIntegrator.Compute(new ReadOnlySpan<Line>(new[]{line}), cov, carry);
for (int r=0;r<Tile.Height;r++)
{
    for (int c=0;c<Tile.Width;c++)
    {
        Console.Write($"{cov[c*Tile.Height + r],4}");
    }
    Console.WriteLine();
}
