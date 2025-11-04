using System.Buffers;
using PrefixSumSimd;

namespace PrefixSumSimd.Tests;

public class PrefixScanParallelTests
{
    [Fact]
    public void ExclusiveScanParallelMatchesSequential()
    {
        var rng = new Random(99);
        var data = Enumerable.Range(0, 1 << 16).Select(_ => rng.Next(-5, 5)).ToArray();
        var sequential = new int[data.Length];
        var parallel = new int[data.Length];

        PrefixScan.ExclusiveScan(data, sequential);
        PrefixScan.ExclusiveScanParallel(data, parallel);

        Assert.Equal(sequential, parallel);
    }

    [Fact]
    public void ExclusiveSegmentedScanHonorsSegments()
    {
        var data = Enumerable.Range(1, 32).ToArray();
        var segments = new[] { 8, 8, 8, 8 };
        var destination = new int[data.Length];

        PrefixScan.ExclusiveSegmentedScan(data, segments, destination);
        var reference = new int[data.Length];
        int consumed = 0;
        foreach (int length in segments)
        {
            int carry = 0;
            for (int i = 0; i < length; i++)
            {
                reference[consumed + i] = carry;
                carry += data[consumed + i];
            }
            consumed += length;
        }

        Assert.Equal(reference, destination);
    }

    [Fact]
    public void ExclusiveScanToWriterProducesSameResult()
    {
        var data = Enumerable.Range(0, 128).Select(i => i % 4).ToArray();
        var sequential = new int[data.Length];
        var writer = new ArrayBufferWriter<int>();

        PrefixScan.ExclusiveScan(data, sequential);
        PrefixScan.ExclusiveScan(data, writer);

        Assert.Equal(sequential, writer.WrittenSpan.ToArray());
    }
}
