using System.Runtime.Intrinsics.X86;
using BenchmarkDotNet.Attributes;
using PrefixSumSimd;

namespace PrefixSumBenchmarks;

[MemoryDiagnoser]
public class PrefixScanBenchmarks
{
    private int[] _source = Array.Empty<int>();
    private int[] _destination = Array.Empty<int>();

    [Params(1_024, 16_384, 262_144)]
    public int Length { get; set; }

    [ParamsSource(nameof(GetBackends))]
    public PrefixScanBackend Backend { get; set; }

    public IEnumerable<PrefixScanBackend> GetBackends()
    {
        yield return PrefixScanBackend.Scalar;

        if (Sse2.IsSupported)
        {
            yield return PrefixScanBackend.Sse2;
        }

        if (Avx2.IsSupported)
        {
            yield return PrefixScanBackend.Avx2;
        }

        if (Avx512F.IsSupported)
        {
            yield return PrefixScanBackend.Avx512;
        }

        yield return PrefixScanBackend.Auto;
    }

    [GlobalSetup]
    public void Setup()
    {
        _source = new int[Length];
        _destination = new int[Length];
        var rng = new Random(1234);

        for (int i = 0; i < _source.Length; i++)
        {
            // Keep values small to avoid integer overflow in large scans.
            _source[i] = rng.Next(-8, 8);
        }
    }

    [IterationSetup]
    public void IterationSetup()
    {
        Array.Clear(_destination);
    }

    [Benchmark]
    public int ExclusiveScan()
    {
        PrefixScan.ExclusiveScan(_source, _destination, Backend);
        return _destination[^1];
    }
}
