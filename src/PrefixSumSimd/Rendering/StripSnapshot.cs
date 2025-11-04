namespace PrefixSumSimd.Rendering;

/// <summary>
/// Immutable snapshot of strip data and alpha coverage.
/// </summary>
public sealed class StripSnapshot
{
    public StripSnapshot(ReadOnlySpan<Strip> strips, ReadOnlySpan<byte> alpha)
    {
        Strips = strips.ToArray();
        Alpha = alpha.ToArray();
    }

    public Strip[] Strips { get; }

    public byte[] Alpha { get; }

    public ReadOnlySpan<Strip> GetStripsSpan() => Strips;

    public ReadOnlySpan<byte> GetAlphaSpan() => Alpha;
}
