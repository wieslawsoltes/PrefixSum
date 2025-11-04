using System.Buffers;
using BenchmarkDotNet.Attributes;
using PrefixSumSimd;

namespace PrefixSumBenchmarks;

[MemoryDiagnoser]
public class PrefixScanStreamingBenchmarks
{
    private int[] _source = Array.Empty<int>();
    private ArrayBufferWriter<int> _writer = new();

    [Params(1_048_576)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _source = new int[Length];
        var rng = new Random(123);
        for (int i = 0; i < _source.Length; i++)
        {
            _source[i] = rng.Next(-2, 2);
        }
    }

    [IterationSetup]
    public void IterationSetup()
    {
        _writer = new ArrayBufferWriter<int>(_source.Length);
    }

    [Benchmark]
    public int ExclusiveScanToWriter()
    {
        PrefixScan.ExclusiveScan(_source, _writer);
        var span = _writer.WrittenSpan;
        return span[^1];
    }
}
