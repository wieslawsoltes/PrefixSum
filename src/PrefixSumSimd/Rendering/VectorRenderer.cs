using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using PrefixSumSimd.Geometry;

namespace PrefixSumSimd.Rendering;

/// <summary>
/// High-level vector renderer entry point.
/// </summary>
public sealed class VectorRenderer : IDisposable
{
    private readonly StripGenerator _stripGenerator = new();
    private readonly StripStorage _scratchStorage = new();
    private readonly CommandBuffer _commandBuffer = new();
    private readonly CpuCompositor _compositor = new();
    private readonly List<Line> _strokeScratch = new();
    private bool _disposed;

    public void RenderCommands(ReadOnlySpan<Command> commands, ReadOnlySpan<Line> lines, ushort widthPixels, ushort heightPixels, Pixmap target, uint defaultColor)
    {
        ThrowIfDisposed();

        if (commands.IsEmpty)
        {
            return;
        }

        _commandBuffer.Clear();
        bool storageInitialized = false;

        foreach (ref readonly var command in commands)
        {
            if (command.LineCount == 0)
            {
                continue;
            }

            var geometry = ResolveGeometry(command, lines);
            if (geometry.IsEmpty)
            {
                continue;
            }

            if (!storageInitialized)
            {
                _scratchStorage.SetMode(StripGenerationMode.Replace);
                storageInitialized = true;
            }
            else
            {
                _scratchStorage.SetMode(StripGenerationMode.Append);
            }

            int stripStart = _scratchStorage.StripCount;
            _stripGenerator.Generate(geometry, widthPixels, heightPixels, _scratchStorage, command.Type, command.StrokeWidth);
            int stripCount = _scratchStorage.StripCount - stripStart;
            if (stripCount > 0)
            {
                uint resolvedColor = command.Color != 0 ? command.Color : defaultColor;
                _commandBuffer.Add(new RenderCommand(command.Type, stripStart, stripCount, command.StrokeWidth, resolvedColor));
            }
        }

        if (!storageInitialized || _commandBuffer.Count == 0)
        {
            _scratchStorage.SetMode(StripGenerationMode.Replace);
            return;
        }

        var snapshot = new StripSnapshot(_scratchStorage.GetStripsSpan(), _scratchStorage.GetAlphaSpan());
        _compositor.Composite(_commandBuffer.GetSpan(), snapshot, target, defaultColor);
        _scratchStorage.SetMode(StripGenerationMode.Replace);
    }

    public void RenderToPixmap(ReadOnlySpan<Line> lines, ushort widthPixels, ushort heightPixels, Pixmap target, uint color)
    {
        if (target.Width != widthPixels || target.Height != heightPixels)
        {
            throw new ArgumentException("Pixmap dimensions must match render target.");
        }

        Span<Command> command = stackalloc Command[1];
        command[0] = new Command(CommandType.Fill, 0, lines.Length, 0f, color);
        RenderCommands(command, lines, widthPixels, heightPixels, target, color);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(VectorRenderer));
        }
    }

    private ReadOnlySpan<Line> ResolveGeometry(in Command command, ReadOnlySpan<Line> lines)
    {
        var slice = lines.Slice(command.LineOffset, command.LineCount);
        if (slice.IsEmpty || command.Type != CommandType.Stroke)
        {
            return slice;
        }

        StrokeFlattener.Flatten(slice, command.StrokeWidth, _strokeScratch);
        return CollectionsMarshal.AsSpan(_strokeScratch);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _scratchStorage.Dispose();
        _strokeScratch.Clear();
        _disposed = true;
    }
}
