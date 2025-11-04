using System.Numerics;

namespace PrefixSumSimd.Rendering;

public enum CommandType
{
    Stroke,
    Fill,
}

public readonly struct Command
{
    public CommandType Type { get; }
    public int LineOffset { get; }
    public int LineCount { get; }
    public float StrokeWidth { get; }
    public uint Color { get; }

    public Command(CommandType type, int lineOffset, int lineCount, float strokeWidth, uint color)
    {
        Type = type;
        LineOffset = lineOffset;
        LineCount = lineCount;
        StrokeWidth = strokeWidth;
        Color = color;
    }
}
