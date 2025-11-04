using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace PrefixSumSimd;

/// <summary>
/// SIMD-accelerated prefix scan (exclusive) for 32-bit floating-point values.
/// </summary>
public static class PrefixScanFloat
{
    /// <summary>
    /// Computes the exclusive prefix sum of <paramref name="source"/> into <paramref name="destination"/>.
    /// </summary>
    public static void ExclusiveScan(ReadOnlySpan<float> source, Span<float> destination, PrefixScanBackend backend = PrefixScanBackend.Auto)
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

    private static PrefixScanBackend ResolveBackend(PrefixScanBackend backend)
    {
        if (backend == PrefixScanBackend.Auto)
        {
            if (Avx512F.IsSupported)
            {
                return PrefixScanBackend.Avx512;
            }

            if (Avx.IsSupported)
            {
                return PrefixScanBackend.Avx2;
            }

            if (Sse.IsSupported && Sse2.IsSupported)
            {
                return PrefixScanBackend.Sse2;
            }

            return PrefixScanBackend.Scalar;
        }

        return backend switch
        {
            PrefixScanBackend.Avx512 when !Avx512F.IsSupported
                => throw new PlatformNotSupportedException("AVX-512 is not supported on this machine."),
            PrefixScanBackend.Avx2 when !Avx.IsSupported
                => throw new PlatformNotSupportedException("AVX is not supported on this machine."),
            PrefixScanBackend.Sse2 when !(Sse.IsSupported && Sse2.IsSupported)
                => throw new PlatformNotSupportedException("SSE/SSE2 are not supported on this machine."),
            _ => backend,
        };
    }

    private static void ExclusiveScanResolved(ReadOnlySpan<float> source, Span<float> destination, PrefixScanBackend backend)
    {
        switch (backend)
        {
            case PrefixScanBackend.Avx512:
                _ = ExclusiveScanAvx512(source, destination, 0f);
                break;
            case PrefixScanBackend.Avx2:
                _ = ExclusiveScanAvx(source, destination, 0f);
                break;
            case PrefixScanBackend.Sse2:
                _ = ExclusiveScanSse(source, destination, 0f);
                break;
            case PrefixScanBackend.Scalar:
                _ = ExclusiveScanScalar(source, destination, 0f);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(backend));
        }
    }

    internal static float ExclusiveScanBlock(ReadOnlySpan<float> source, Span<float> destination, float carry, PrefixScanBackend backend = PrefixScanBackend.Auto)
    {
        var resolved = ResolveBackend(backend);
        return resolved switch
        {
            PrefixScanBackend.Avx512 => ExclusiveScanAvx512(source, destination, carry),
            PrefixScanBackend.Avx2 => ExclusiveScanAvx(source, destination, carry),
            PrefixScanBackend.Sse2 => ExclusiveScanSse(source, destination, carry),
            PrefixScanBackend.Scalar => ExclusiveScanScalar(source, destination, carry),
            _ => throw new ArgumentOutOfRangeException(nameof(backend)),
        };
    }

    private static float ExclusiveScanAvx512(ReadOnlySpan<float> source, Span<float> destination, float carry)
    {
        int i = 0;

        unsafe
        {
            fixed (float* srcPtr = source)
            fixed (float* dstPtr = destination)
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

            if (Avx.IsSupported)
            {
                carry = ExclusiveScanAvx(remainingSrc, remainingDst, carry);
            }
            else if (Sse.IsSupported && Sse2.IsSupported)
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

    private static float ExclusiveScanAvx(ReadOnlySpan<float> source, Span<float> destination, float carry)
    {
        int i = 0;

        unsafe
        {
            fixed (float* srcPtr = source)
            fixed (float* dstPtr = destination)
            {
                int length = source.Length;
                for (; i + 8 <= length; i += 8)
                {
                    var input = Avx.LoadVector256(srcPtr + i);
                    var inclusive = InclusiveScanVector256(input);
                    var exclusive = Avx.Add(Avx.Subtract(inclusive, input), Vector256.Create(carry));
                    Avx.Store(dstPtr + i, exclusive);
                    carry += ExtractLast(inclusive);
                }
            }
        }

        if (i < source.Length)
        {
            var remainingSrc = source[i..];
            var remainingDst = destination[i..];

            if (Sse.IsSupported && Sse2.IsSupported)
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

    private static float ExclusiveScanSse(ReadOnlySpan<float> source, Span<float> destination, float carry)
    {
        if (!(Sse.IsSupported && Sse2.IsSupported))
        {
            return ExclusiveScanScalar(source, destination, carry);
        }

        int i = 0;

        unsafe
        {
            fixed (float* srcPtr = source)
            fixed (float* dstPtr = destination)
            {
                int length = source.Length;
                for (; i + 4 <= length; i += 4)
                {
                    var input = Sse.LoadVector128(srcPtr + i);
                    var inclusive = InclusiveScanVector128(input);
                    var exclusive = Sse.Add(Sse.Subtract(inclusive, input), Vector128.Create(carry));
                    Sse.Store(dstPtr + i, exclusive);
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

    private static float ExclusiveScanScalar(ReadOnlySpan<float> source, Span<float> destination, float carry)
    {
        for (int i = 0; i < source.Length; i++)
        {
            destination[i] = carry;
            carry += source[i];
        }

        return carry;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> InclusiveScanVector128(Vector128<float> value)
    {
        var tmp = Sse2.ShiftLeftLogical128BitLane(value.AsInt32(), 4).AsSingle();
        value = Sse.Add(value, tmp);

        tmp = Sse2.ShiftLeftLogical128BitLane(value.AsInt32(), 8).AsSingle();
        value = Sse.Add(value, tmp);

        tmp = Sse2.ShiftLeftLogical128BitLane(value.AsInt32(), 12).AsSingle();
        value = Sse.Add(value, tmp);

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector256<float> InclusiveScanVector256(Vector256<float> value)
    {
        var lower = value.GetLower();
        var upper = value.GetUpper();

        lower = InclusiveScanVector128(lower);
        float lowerTotal = ExtractLast(lower);

        upper = InclusiveScanVector128(upper);
        upper = Sse.Add(upper, Vector128.Create(lowerTotal));

        return Vector256.Create(lower, upper);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector512<float> InclusiveScanVector512(Vector512<float> value)
    {
        var lower = Avx512F.ExtractVector256(value, 0);
        var upper = Avx512F.ExtractVector256(value, 1);

        lower = InclusiveScanVector256(lower);
        float lowerTotal = ExtractLast(lower);

        upper = InclusiveScanVector256(upper);
        upper = Avx.Add(upper, Vector256.Create(lowerTotal));

        var result = Vector512<float>.Zero;
        result = Avx512F.InsertVector256(result, lower, 0);
        result = Avx512F.InsertVector256(result, upper, 1);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float ExtractLast(Vector128<float> value)
    {
        if (Sse41.IsSupported)
        {
            return Sse41.Extract(value, 3);
        }

        Span<float> tmp = stackalloc float[4];
        unsafe
        {
            fixed (float* p = tmp)
            {
                Sse.Store(p, value);
                return p[3];
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float ExtractLast(Vector256<float> value)
    {
        return ExtractLast(value.GetUpper());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float ExtractLast(Vector512<float> value)
    {
        var upper = Avx512F.ExtractVector256(value, 1);
        return ExtractLast(upper);
    }
}
