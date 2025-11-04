using System.Buffers;

namespace PrefixSumSimd.Rendering;

public enum StripGenerationMode
{
    Replace,
    Append,
}

/// <summary>
/// Pooled storage for strips and alpha coverage buffers.
/// </summary>
public sealed class StripStorage : IDisposable
{
    private Strip[] _stripBuffer;
    private byte[] _alphaBuffer;
    private int _stripCount;
    private int _alphaCount;
    private bool _disposed;

    public StripStorage()
    {
        _stripBuffer = Array.Empty<Strip>();
        _alphaBuffer = Array.Empty<byte>();
    }

    public StripGenerationMode Mode { get; private set; } = StripGenerationMode.Replace;

    public int StripCount => _stripCount;

    public int AlphaCount => _alphaCount;

    public void SetMode(StripGenerationMode mode) => Mode = mode;

    public ReadOnlySpan<Strip> GetStripsSpan() => _stripBuffer.AsSpan(0, _stripCount);

    public ReadOnlySpan<byte> GetAlphaSpan() => _alphaBuffer.AsSpan(0, _alphaCount);

    internal (int stripBase, int alphaBase) BeginGeneration()
    {
        ThrowIfDisposed();
        if (Mode == StripGenerationMode.Replace)
        {
            _stripCount = 0;
            _alphaCount = 0;
        }

        return (_stripCount, _alphaCount);
    }

    internal void AddStrip(in Strip strip)
    {
        EnsureStripCapacity(1);
        _stripBuffer[_stripCount++] = strip;
    }

    internal void AddAlpha(byte alpha)
    {
        EnsureAlphaCapacity(1);
        _alphaBuffer[_alphaCount++] = alpha;
    }

    public StripStorage Clone()
    {
        ThrowIfDisposed();
        var clone = new StripStorage();
        clone.EnsureStripCapacity(_stripCount);
        clone.EnsureAlphaCapacity(_alphaCount);
        _stripBuffer.AsSpan(0, _stripCount).CopyTo(clone._stripBuffer);
        _alphaBuffer.AsSpan(0, _alphaCount).CopyTo(clone._alphaBuffer);
        clone._stripCount = _stripCount;
        clone._alphaCount = _alphaCount;
        return clone;
    }

    public void Clear()
    {
        ThrowIfDisposed();
        ReturnStripBuffer();
        ReturnAlphaBuffer();
        _stripBuffer = Array.Empty<Strip>();
        _alphaBuffer = Array.Empty<byte>();
        _stripCount = 0;
        _alphaCount = 0;
    }

    private void EnsureStripCapacity(int additional)
    {
        int required = _stripCount + additional;
        if (_stripBuffer.Length >= required)
        {
            return;
        }

        int newSize = _stripBuffer.Length == 0 ? Math.Max(64, required) : Math.Max(required, _stripBuffer.Length * 2);
        var newBuffer = ArrayPool<Strip>.Shared.Rent(newSize);
        if (_stripCount > 0)
        {
            _stripBuffer.AsSpan(0, _stripCount).CopyTo(newBuffer);
        }

        ReturnStripBuffer();
        _stripBuffer = newBuffer;
    }

    private void EnsureAlphaCapacity(int additional)
    {
        int required = _alphaCount + additional;
        if (_alphaBuffer.Length >= required)
        {
            return;
        }

        int newSize = _alphaBuffer.Length == 0 ? Math.Max(128, required) : Math.Max(required, _alphaBuffer.Length * 2);
        var newBuffer = ArrayPool<byte>.Shared.Rent(newSize);
        if (_alphaCount > 0)
        {
            _alphaBuffer.AsSpan(0, _alphaCount).CopyTo(newBuffer);
        }

        ReturnAlphaBuffer();
        _alphaBuffer = newBuffer;
    }

    private void ReturnStripBuffer()
    {
        if (_stripBuffer.Length > 0)
        {
            ArrayPool<Strip>.Shared.Return(_stripBuffer, clearArray: false);
        }
    }

    private void ReturnAlphaBuffer()
    {
        if (_alphaBuffer.Length > 0)
        {
            ArrayPool<byte>.Shared.Return(_alphaBuffer, clearArray: false);
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(StripStorage));
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        ReturnStripBuffer();
        ReturnAlphaBuffer();
        _stripBuffer = Array.Empty<Strip>();
        _alphaBuffer = Array.Empty<byte>();
        _disposed = true;
    }
}
