using BenchmarkDotNet.Running;
using PrefixSumBenchmarks;

BenchmarkSwitcher.FromTypes(new[]
{
    typeof(PrefixScanBenchmarks),
    typeof(PrefixScanFloatBenchmarks),
    typeof(PrefixScanParallelBenchmarks),
    typeof(PrefixScanStreamingBenchmarks),
    typeof(TileCoverageBenchmarks)
}).Run(args);
