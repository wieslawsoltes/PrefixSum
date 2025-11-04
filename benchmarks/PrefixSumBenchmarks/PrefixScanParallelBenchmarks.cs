using BenchmarkDotNet.Attributes;
using PrefixSumSimd;

namespace PrefixSumBenchmarks;

[MemoryDiagnoser]
public class PrefixScanParallelBenchmarks
{
    private int[] _source = Array.Empty<int>();
    private int[] _destination = Array.Empty<int>();
    private int[] _segmentLengths = Array.Empty<int>();

    [Params(1_048_576)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _source = new int[Length];
        _destination = new int[Length];
        var rng = new Random(42);
        for (int i = 0; i < _source.Length; i++)
        {
            _source[i] = rng.Next(-4, 4);
        }

        int segments = Environment.ProcessorCount * 4;
        _segmentLengths = Enumerable.Repeat(Length / segments, segments).ToArray();
        int remainder = Length - (_segmentLengths[0] * segments);
        if (remainder > 0)
        {
            Array.Resize(ref _segmentLengths, segments + 1);
            _segmentLengths[^1] = remainder;
        }
    }

    [IterationSetup]
    public void IterationSetup()
    {
        Array.Clear(_destination);
    }

    [Benchmark]
    public int ExclusiveScanParallel()
    {
        PrefixScan.ExclusiveScanParallel(_source, _destination);
        return _destination[^1];
    }

    [Benchmark]
    public int ExclusiveSegmentedScan()
    {
        PrefixScan.ExclusiveSegmentedScan(_source, _segmentLengths, _destination);
        return _destination[^1];
    }
}
