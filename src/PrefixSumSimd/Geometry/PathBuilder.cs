using System.Collections.Generic;
using System.Numerics;

namespace PrefixSumSimd.Geometry;

/// <summary>
/// Minimal path builder supporting move, line, and close commands; produces line segments for rasterization.
/// </summary>
public sealed class PathBuilder
{
    private readonly List<Line> _segments = new();
    private Vector2 _currentPoint;
    private Vector2 _subpathStart;
    private bool _hasCurrent;
    private bool _subpathOpen;

    public void MoveTo(Vector2 point)
    {
        _currentPoint = point;
        _subpathStart = point;
        _hasCurrent = true;
        _subpathOpen = true;
    }

    public void LineTo(Vector2 point)
    {
        if (!_hasCurrent)
        {
            MoveTo(point);
            return;
        }

        _segments.Add(new Line(_currentPoint, point));
        _currentPoint = point;
    }

    public void ClosePath()
    {
        if (_subpathOpen && _hasCurrent && _currentPoint != _subpathStart)
        {
            _segments.Add(new Line(_currentPoint, _subpathStart));
        }
        _subpathOpen = false;
    }

    public IReadOnlyList<Line> Segments => _segments;

    public void Clear()
    {
        _segments.Clear();
        _hasCurrent = false;
        _subpathOpen = false;
    }
}
