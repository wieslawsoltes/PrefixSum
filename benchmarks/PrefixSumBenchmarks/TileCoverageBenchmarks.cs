using System.Numerics;
using BenchmarkDotNet.Attributes;
using PrefixSumSimd.Geometry;
using PrefixSumSimd.Rendering;
using PrefixSumSimd.Tiling;

namespace PrefixSumBenchmarks;

[MemoryDiagnoser]
public class TileCoverageBenchmarks
{
    private readonly Line[] _sample;
    private readonly byte[] _scratch;
    private readonly Vector2 _origin = Vector2.Zero;

    public TileCoverageBenchmarks()
    {
        _sample = SampleScenes.CreateStarLines();
        _scratch = new byte[Tile.Width * Tile.Height];
        _carry = new float[Tile.Height];
    }

    private readonly float[] _carry;

    [Benchmark]
    public void AnalyticCoverage()
    {
        Array.Clear(_carry, 0, _carry.Length);
        TileCoverageIntegrator.Compute(_sample, _scratch, _carry);
    }
}
