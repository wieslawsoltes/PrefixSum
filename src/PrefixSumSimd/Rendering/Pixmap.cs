namespace PrefixSumSimd.Rendering;

/// <summary>
/// Simple RGBA pixmap storing 8-bit channels.
/// </summary>
public sealed class Pixmap
{
    public int Width { get; }
    public int Height { get; }
    private readonly byte[] _buffer;
    private static readonly float[] s_srgbToLinear;

    public Pixmap(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException("Pixmap dimensions must be positive.");
        }

        Width = width;
        Height = height;
        _buffer = new byte[width * height * 4];
    }

    static Pixmap()
    {
        s_srgbToLinear = new float[256];
        for (int i = 0; i < 256; i++)
        {
            float srgb = i / 255f;
            if (srgb <= 0.04045f)
            {
                s_srgbToLinear[i] = srgb / 12.92f;
            }
            else
            {
                s_srgbToLinear[i] = MathF.Pow((srgb + 0.055f) / 1.055f, 2.4f);
            }
        }
    }

    public Span<byte> Data => _buffer.AsSpan();

    public byte[] ToArray() => _buffer.ToArray();

    public void Clear(uint color)
    {
        byte r = (byte)(color & 0xFF);
        byte g = (byte)((color >> 8) & 0xFF);
        byte b = (byte)((color >> 16) & 0xFF);
        byte a = (byte)((color >> 24) & 0xFF);

        for (int i = 0; i < _buffer.Length; i += 4)
        {
            _buffer[i] = r;
            _buffer[i + 1] = g;
            _buffer[i + 2] = b;
            _buffer[i + 3] = a;
        }
    }

    public void BlendSpan(int x, int y, ReadOnlySpan<byte> coverage, uint color)
    {
        if (y < 0 || y >= Height)
        {
            return;
        }

        byte srcR = (byte)(color & 0xFF);
        byte srcG = (byte)((color >> 8) & 0xFF);
        byte srcB = (byte)((color >> 16) & 0xFF);
        byte srcA = (byte)((color >> 24) & 0xFF);

        int width = coverage.Length;
        int start = Math.Clamp(x, 0, Width);
        int end = Math.Clamp(x + width, 0, Width);
        int offset = (y * Width + start) * 4;

        for (int i = start; i < end; i++)
        {
            byte alpha = coverage[i - x];
            float a = alpha / 255f;
            float inv = 1f - a;

            float dstRLinear = ToLinear(_buffer[offset]);
            float dstGLinear = ToLinear(_buffer[offset + 1]);
            float dstBLinear = ToLinear(_buffer[offset + 2]);

            float srcRLinear = ToLinear(srcR);
            float srcGLinear = ToLinear(srcG);
            float srcBLinear = ToLinear(srcB);

            float outR = srcRLinear * a + dstRLinear * inv;
            float outG = srcGLinear * a + dstGLinear * inv;
            float outB = srcBLinear * a + dstBLinear * inv;

            _buffer[offset] = FromLinear(outR);
            _buffer[offset + 1] = FromLinear(outG);
            _buffer[offset + 2] = FromLinear(outB);
            _buffer[offset + 3] = 255;

            offset += 4;
        }
    }

    public void FillSpan(int x, int y, int width, uint color)
    {
        if (y < 0 || y >= Height || width <= 0)
        {
            return;
        }

        int start = Math.Clamp(x, 0, Width);
        int end = Math.Clamp(x + width, 0, Width);
        if (start >= end)
        {
            return;
        }

        byte r = (byte)(color & 0xFF);
        byte g = (byte)((color >> 8) & 0xFF);
        byte b = (byte)((color >> 16) & 0xFF);
        byte a = (byte)((color >> 24) & 0xFF);

        int offset = (y * Width + start) * 4;
        for (int i = start; i < end; i++)
        {
            _buffer[offset] = r;
            _buffer[offset + 1] = g;
            _buffer[offset + 2] = b;
            _buffer[offset + 3] = a;
            offset += 4;
        }
    }

    private static float ToLinear(byte value) => s_srgbToLinear[value];

    private static byte FromLinear(float value)
    {
        value = Math.Clamp(value, 0f, 1f);
        float srgb;
        if (value <= 0.0031308f)
        {
            srgb = value * 12.92f;
        }
        else
        {
            srgb = 1.055f * MathF.Pow(value, 1f / 2.4f) - 0.055f;
        }
        return (byte)MathF.Round(srgb * 255f);
    }
}
