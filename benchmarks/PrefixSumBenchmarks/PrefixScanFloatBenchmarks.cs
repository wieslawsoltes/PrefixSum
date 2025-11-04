using System.Runtime.Intrinsics.X86;
using BenchmarkDotNet.Attributes;
using PrefixSumSimd;

namespace PrefixSumBenchmarks;

[MemoryDiagnoser]
public class PrefixScanFloatBenchmarks
{
    private float[] _source = Array.Empty<float>();
    private float[] _destination = Array.Empty<float>();

    [Params(1_024, 16_384, 262_144)]
    public int Length { get; set; }

    [ParamsSource(nameof(GetBackends))]
    public PrefixScanBackend Backend { get; set; }

    public IEnumerable<PrefixScanBackend> GetBackends()
    {
        yield return PrefixScanBackend.Scalar;

        if (Sse.IsSupported && Sse2.IsSupported)
        {
            yield return PrefixScanBackend.Sse2;
        }

        if (Avx.IsSupported)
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
        _source = new float[Length];
        _destination = new float[Length];
        var rng = new Random(5678);

        for (int i = 0; i < _source.Length; i++)
        {
            _source[i] = (float)(rng.NextDouble() - 0.5);
        }
    }

    [IterationSetup]
    public void IterationSetup()
    {
        Array.Clear(_destination);
    }

    [Benchmark]
    public float ExclusiveScan()
    {
        PrefixScanFloat.ExclusiveScan(_source, _destination, Backend);
        return _destination[^1];
    }
}
