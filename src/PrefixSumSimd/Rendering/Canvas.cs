using System.Numerics;
using System.Runtime.InteropServices;
using PrefixSumSimd.Geometry;

namespace PrefixSumSimd.Rendering;

/// <summary>
/// Immediate-mode canvas that records vector commands into a reusable buffer.
/// </summary>
public sealed class Canvas
{
    private readonly List<Line> _lines = new();
    private readonly List<Command> _commands = new();

    public ushort Width { get; }
    public ushort Height { get; }

    public Canvas(ushort width, ushort height)
    {
        Width = width;
        Height = height;
    }

    public void Clear()
    {
        _lines.Clear();
        _commands.Clear();
    }

    public void DrawLine(Vector2 start, Vector2 end, float width = 1f, uint color = 0xFFFFFFFF)
    {
        int offset = _lines.Count;
        _lines.Add(new Line(start, end));
        _commands.Add(new Command(CommandType.Stroke, offset, 1, width, color));
    }

    public void FillPath(PathBuilder path, uint color = 0xFFFFFFFF)
    {
        if (path == null)
        {
            throw new ArgumentNullException(nameof(path));
        }
        var segments = path.Segments;
        if (segments.Count == 0)
        {
            return;
        }

        int offset = _lines.Count;
        _lines.AddRange(segments);
        _commands.Add(new Command(CommandType.Fill, offset, segments.Count, 0f, color));
    }

    public ReadOnlySpan<Line> GetLinesSpan() => CollectionsMarshal.AsSpan(_lines);

    public ReadOnlySpan<Command> GetCommandsSpan() => CollectionsMarshal.AsSpan(_commands);

    public void Render(VectorRenderer renderer, Pixmap target, uint color)
    {
        renderer.RenderCommands(GetCommandsSpan(), GetLinesSpan(), Width, Height, target, color);
    }
}
