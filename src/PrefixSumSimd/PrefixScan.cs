using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Threading.Tasks;

namespace PrefixSumSimd;

/// <summary>
/// SIMD execution backends for the prefix scan implementation.
/// </summary>
public enum PrefixScanBackend
{
    Auto,
    Scalar,
    Sse2,
    Avx2,
    Avx512
}

/// <summary>
/// SIMD-accelerated prefix scan (exclusive) for 32-bit integers.
/// </summary>
public static class PrefixScan
{
    /// <summary>
    /// Computes the exclusive prefix sum of <paramref name="source"/> into <paramref name="destination"/>.
    /// </summary>
    /// <remarks>
    /// The output satisfies <c>destination[i] = sum(source[0..i))</c>.
    /// <paramref name="destination"/> may alias <paramref name="source"/>.
    /// </remarks>
    public static void ExclusiveScan(ReadOnlySpan<int> source, Span<int> destination, PrefixScanBackend backend = PrefixScanBackend.Auto)
    {
        if (destination.Length < source.Length)
        {
            throw new ArgumentException("Destination span is too small.", nameof(destination));
        }

        if (source.IsEmpty)
        {
            return;
        }

        var resolved = ResolveBackend(backend);
        ExclusiveScanResolved(source, destination, resolved);
    }

    /// <summary>
    /// Computes the exclusive prefix sum using a two-pass parallel algorithm with work-stealing style scheduling.
    /// </summary>
    public static void ExclusiveScanParallel(ReadOnlySpan<int> source, Span<int> destination, int minChunkSize = 1 << 15, PrefixScanBackend backend = PrefixScanBackend.Auto)
    {
        if (destination.Length < source.Length)
        {
            throw new ArgumentException("Destination span is too small.", nameof(destination));
        }

        if (source.IsEmpty)
        {
            return;
        }

        if (source.Length < minChunkSize || Environment.ProcessorCount == 1)
        {
            ExclusiveScan(source, destination, backend);
            return;
        }

        var resolved = ResolveBackend(backend);

        int length = source.Length;
        int chunkSize = Math.Max(minChunkSize, length / (Environment.ProcessorCount * 2));
        int chunkCount = (length + chunkSize - 1) / chunkSize;
        var chunkTotals = new int[chunkCount];

        var srcBuffer = ArrayPool<int>.Shared.Rent(length);
        var dstBuffer = ArrayPool<int>.Shared.Rent(length);
        try
        {
            source.CopyTo(srcBuffer);

            Parallel.For(0, chunkCount, i =>
            {
                int start = i * chunkSize;
                int end = Math.Min(start + chunkSize, length);
                if (start >= end)
                {
                    return;
                }
                var srcSlice = new ReadOnlySpan<int>(srcBuffer, start, end - start);
                var dstSlice = new Span<int>(dstBuffer, start, end - start);
                ExclusiveScanResolved(srcSlice, dstSlice, resolved);
                int total = dstSlice[^1] + srcSlice[^1];
                chunkTotals[i] = total;
            });

            int prefix = 0;
            for (int i = 0; i < chunkTotals.Length; i++)
            {
                int total = chunkTotals[i];
                chunkTotals[i] = prefix;
                prefix += total;
            }

            Parallel.For(0, chunkCount, i =>
            {
                int start = i * chunkSize;
                int end = Math.Min(start + chunkSize, length);
                int offset = chunkTotals[i];
                for (int idx = start; idx < end; idx++)
                {
                    dstBuffer[idx] += offset;
                }
            });

            dstBuffer.AsSpan(0, length).CopyTo(destination);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(srcBuffer);
            ArrayPool<int>.Shared.Return(dstBuffer);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static PrefixScanBackend ResolveBackend(PrefixScanBackend backend)
    {
        if (backend == PrefixScanBackend.Auto)
        {
            if (Avx512F.IsSupported)
            {
                return PrefixScanBackend.Avx512;
            }

            if (Avx2.IsSupported)
            {
                return PrefixScanBackend.Avx2;
            }

            if (Sse2.IsSupported)
            {
                return PrefixScanBackend.Sse2;
            }

            return PrefixScanBackend.Scalar;
        }

        return backend switch
        {
            PrefixScanBackend.Avx512 when !Avx512F.IsSupported
                => throw new PlatformNotSupportedException("AVX-512 is not supported on this machine."),
            PrefixScanBackend.Avx2 when !Avx2.IsSupported
                => throw new PlatformNotSupportedException("AVX2 is not supported on this machine."),
            PrefixScanBackend.Sse2 when !Sse2.IsSupported
                => throw new PlatformNotSupportedException("SSE2 is not supported on this machine."),
            _ => backend,
        };
    }

    private static void ExclusiveScanResolved(ReadOnlySpan<int> source, Span<int> destination, PrefixScanBackend backend)
    {
        switch (backend)
        {
            case PrefixScanBackend.Avx512:
                _ = ExclusiveScanAvx512(source, destination, 0);
                break;
            case PrefixScanBackend.Avx2:
                _ = ExclusiveScanAvx2(source, destination, 0);
                break;
            case PrefixScanBackend.Sse2:
                _ = ExclusiveScanSse(source, destination, 0);
                break;
            case PrefixScanBackend.Scalar:
                _ = ExclusiveScanScalar(source, destination, 0);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(backend));
        }
    }

    internal static int ExclusiveScanBlock(ReadOnlySpan<int> source, Span<int> destination, int carry, PrefixScanBackend backend = PrefixScanBackend.Auto)
    {
        var resolved = ResolveBackend(backend);
        return resolved switch
        {
            PrefixScanBackend.Avx512 => ExclusiveScanAvx512(source, destination, carry),
            PrefixScanBackend.Avx2 => ExclusiveScanAvx2(source, destination, carry),
            PrefixScanBackend.Sse2 => ExclusiveScanSse(source, destination, carry),
            PrefixScanBackend.Scalar => ExclusiveScanScalar(source, destination, carry),
            _ => throw new ArgumentOutOfRangeException(nameof(backend)),
        };
    }

    /// <summary>
    /// Computes exclusive scans over a sequence segmented by the supplied lengths.
    /// </summary>
    public static void ExclusiveSegmentedScan(ReadOnlySpan<int> source, ReadOnlySpan<int> segmentLengths, Span<int> destination)
    {
        if (destination.Length < source.Length)
        {
            throw new ArgumentException("Destination span is too small.", nameof(destination));
        }

        int consumed = 0;
        for (int segment = 0; segment < segmentLengths.Length; segment++)
        {
            int length = segmentLengths[segment];
            if (length < 0 || consumed + length > source.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(segmentLengths), "Segment lengths exceed source length.");
            }

            var srcSlice = source.Slice(consumed, length);
            var dstSlice = destination.Slice(consumed, length);
            ExclusiveScan(srcSlice, dstSlice);
            consumed += length;
        }

        if (consumed != source.Length)
        {
            throw new ArgumentException("Segment lengths do not sum to the source length.", nameof(segmentLengths));
        }
    }

    /// <summary>
    /// Writes the exclusive scan into the provided <see cref="IBufferWriter{T}"/>.
    /// </summary>
    public static void ExclusiveScan(ReadOnlySpan<int> source, IBufferWriter<int> writer, PrefixScanBackend backend = PrefixScanBackend.Auto)
    {
        if (source.IsEmpty)
        {
            return;
        }

        var span = writer.GetSpan(source.Length);
        ExclusiveScan(source, span, backend);
        writer.Advance(source.Length);
    }

    private static int ExclusiveScanAvx512(ReadOnlySpan<int> source, Span<int> destination, int carry)
    {
        int i = 0;

        unsafe
        {
            fixed (int* srcPtr = source)
            fixed (int* dstPtr = destination)
            {
                int length = source.Length;
                for (; i + 16 <= length; i += 16)
                {
                    var input = Avx512F.LoadVector512(srcPtr + i);
                    var inclusive = InclusiveScanVector512(input);
                    var exclusive = Avx512F.Add(Avx512F.Subtract(inclusive, input), Vector512.Create(carry));
                    Avx512F.Store(dstPtr + i, exclusive);
                    carry += ExtractLast(inclusive);
                }
            }
        }

        if (i < source.Length)
        {
            var remainingSrc = source[i..];
            var remainingDst = destination[i..];

            if (Avx2.IsSupported)
            {
                carry = ExclusiveScanAvx2(remainingSrc, remainingDst, carry);
            }
            else if (Sse2.IsSupported)
            {
                carry = ExclusiveScanSse(remainingSrc, remainingDst, carry);
            }
            else
            {
                carry = ExclusiveScanScalar(remainingSrc, remainingDst, carry);
            }
        }

        return carry;
    }

    private static int ExclusiveScanAvx2(ReadOnlySpan<int> source, Span<int> destination, int carry)
    {
        int i = 0;

        unsafe
        {
            fixed (int* srcPtr = source)
            fixed (int* dstPtr = destination)
            {
                int length = source.Length;
                for (; i + 8 <= length; i += 8)
                {
                    var input = Avx.LoadVector256(srcPtr + i);
                    var inclusive = InclusiveScanVector256(input);
                    var exclusive = Avx2.Add(Avx2.Subtract(inclusive, input), Vector256.Create(carry));
                    Avx.Store(dstPtr + i, exclusive);
                    carry += ExtractLast(inclusive);
                }
            }
        }

        if (i < source.Length)
        {
            var remainingSrc = source[i..];
            var remainingDst = destination[i..];

            if (Sse2.IsSupported)
            {
                carry = ExclusiveScanSse(remainingSrc, remainingDst, carry);
            }
            else
            {
                carry = ExclusiveScanScalar(remainingSrc, remainingDst, carry);
            }
        }

        return carry;
    }

    private static int ExclusiveScanSse(ReadOnlySpan<int> source, Span<int> destination, int carry)
    {
        int i = 0;

        unsafe
        {
            fixed (int* srcPtr = source)
            fixed (int* dstPtr = destination)
            {
                int length = source.Length;
                for (; i + 4 <= length; i += 4)
                {
                    var input = Sse2.LoadVector128(srcPtr + i);
                    var inclusive = InclusiveScanVector128(input);
                    var exclusive = Sse2.Add(Sse2.Subtract(inclusive, input), Vector128.Create(carry));
                    Sse2.Store(dstPtr + i, exclusive);
                    carry += ExtractLast(inclusive);
                }
            }
        }

        if (i < source.Length)
        {
            carry = ExclusiveScanScalar(source[i..], destination[i..], carry);
        }

        return carry;
    }

    private static int ExclusiveScanScalar(ReadOnlySpan<int> source, Span<int> destination, int carry)
    {
        for (int i = 0; i < source.Length; i++)
        {
            destination[i] = carry;
            carry += source[i];
        }

        return carry;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<int> InclusiveScanVector128(Vector128<int> value)
    {
        var tmp = Sse2.ShiftLeftLogical128BitLane(value, 4);
        value = Sse2.Add(value, tmp);

        tmp = Sse2.ShiftLeftLogical128BitLane(value, 8);
        value = Sse2.Add(value, tmp);

        tmp = Sse2.ShiftLeftLogical128BitLane(value, 12);
        value = Sse2.Add(value, tmp);

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector256<int> InclusiveScanVector256(Vector256<int> value)
    {
        var lower = value.GetLower();
        var upper = value.GetUpper();

        lower = InclusiveScanVector128(lower);
        var broadcast = Sse2.Shuffle(lower, 0b11_11_11_11);

        upper = InclusiveScanVector128(upper);
        upper = Sse2.Add(upper, broadcast);

        return Vector256.Create(lower, upper);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector512<int> InclusiveScanVector512(Vector512<int> value)
    {
        var lower = Avx512F.ExtractVector256(value, 0);
        var upper = Avx512F.ExtractVector256(value, 1);

        lower = InclusiveScanVector256(lower);
        int lowerTotal = ExtractLast(lower);

        upper = InclusiveScanVector256(upper);
        upper = Avx2.Add(upper, Vector256.Create(lowerTotal));

        var result = Vector512<int>.Zero;
        result = Avx512F.InsertVector256(result, lower, 0);
        result = Avx512F.InsertVector256(result, upper, 1);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ExtractLast(Vector128<int> value)
    {
        if (Sse41.IsSupported)
        {
            return Sse41.Extract(value, 3);
        }

        Span<int> tmp = stackalloc int[4];
        unsafe
        {
            fixed (int* p = tmp)
            {
                Sse2.Store(p, value);
                return p[3];
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ExtractLast(Vector256<int> value)
    {
        return ExtractLast(value.GetUpper());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ExtractLast(Vector512<int> value)
    {
        var upper = Avx512F.ExtractVector256(value, 1);
        return ExtractLast(upper);
    }
}
