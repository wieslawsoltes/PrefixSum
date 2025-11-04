namespace PrefixSumSimd.Rendering;

/// <summary>
/// Low-level render command emitted after tiling and strip generation.
/// </summary>
public readonly struct RenderCommand
{
    public RenderCommand(CommandType type, int stripOffset, int stripCount, float strokeWidth, uint color)
    {
        Type = type;
        StripOffset = stripOffset;
        StripCount = stripCount;
        StrokeWidth = strokeWidth;
        Color = color;
    }

    public CommandType Type { get; }

    public int StripOffset { get; }

    public int StripCount { get; }

    public float StrokeWidth { get; }

    public uint Color { get; }
}
