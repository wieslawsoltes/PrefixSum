using System;
using System.Collections.Generic;
using System.Numerics;
using PrefixSumSimd.Geometry;

namespace PrefixSumSimd.Rendering;

/// <summary>
/// Converts stroke commands into simple fill geometry by emitting rectangle strips per segment.
/// </summary>
public static class StrokeFlattener
{
    private const float TwoPi = MathF.PI * 2f;

    public static void Flatten(ReadOnlySpan<Line> source, float strokeWidth, List<Line> destination)
    {
        destination.Clear();

        if (source.IsEmpty)
        {
            return;
        }

        var segments = new List<Line>(source.Length);
        for (int i = 0; i < source.Length; i++)
        {
            var segment = source[i];
            var delta = segment.P1 - segment.P0;
            if (delta.LengthSquared() < 1e-6f)
            {
                continue;
            }
            segments.Add(segment);
        }

        if (segments.Count == 0)
        {
            return;
        }

        float radius = MathF.Max(0.5f, MathF.Max(strokeWidth, 0f) * 0.5f);

        var points = new List<Vector2>(segments.Count + 1) { segments[0].P0 };
        for (int i = 0; i < segments.Count; i++)
        {
            points.Add(segments[i].P1);
        }

        var directions = new Vector2[segments.Count];
        var normals = new Vector2[segments.Count];
        for (int i = 0; i < segments.Count; i++)
        {
            var dir = Vector2.Normalize(segments[i].P1 - segments[i].P0);
            directions[i] = dir;
            normals[i] = new Vector2(-dir.Y, dir.X);
        }

        // Body rectangles (skip start closing edge; caps/arcs will close the loop)
        for (int i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];
            var normal = normals[i] * radius;

            var p0 = segment.P0;
            var p1 = segment.P1;

            var p0Outer = p0 + normal;
            var p1Outer = p1 + normal;
            var p1Inner = p1 - normal;
            var p0Inner = p0 - normal;

            destination.Add(new Line(p0Outer, p1Outer));
            destination.Add(new Line(p1Outer, p1Inner));
            destination.Add(new Line(p1Inner, p0Inner));
        }

        // Start cap
        var startNormal = normals[0] * radius;
        AddArc(destination, points[0], -startNormal, startNormal, clockwise: false);

        // Joins
        for (int i = 1; i < points.Count - 1; i++)
        {
            var prevNormal = normals[i - 1] * radius;
            var nextNormal = normals[i] * radius;
            if (Vector2.DistanceSquared(prevNormal, nextNormal) < 1e-6f)
            {
                continue;
            }

            float cross = Cross(directions[i - 1], directions[i]);
            bool clockwise = cross < 0f;
            AddArc(destination, points[i], prevNormal, nextNormal, clockwise);
        }

        // End cap
        var endNormal = normals[^1] * radius;
        AddArc(destination, points[^1], endNormal, -endNormal, clockwise: true);
    }

    private static void AddArc(List<Line> destination, Vector2 center, Vector2 startVec, Vector2 endVec, bool clockwise)
    {
        float radius = startVec.Length();
        if (radius < 1e-6f)
        {
            return;
        }

        float startAngle = MathF.Atan2(startVec.Y, startVec.X);
        float endAngle = MathF.Atan2(endVec.Y, endVec.X);
        float delta = endAngle - startAngle;

        if (clockwise)
        {
            if (delta > 0f)
            {
                delta -= TwoPi;
            }
        }
        else if (delta < 0f)
        {
            delta += TwoPi;
        }

        if (MathF.Abs(delta) < 1e-5f)
        {
            destination.Add(new Line(center + startVec, center + endVec));
            return;
        }

        int segments = Math.Max(6, (int)MathF.Ceiling(MathF.Abs(delta) / (MathF.PI / 12f)));
        float step = delta / segments;
        Vector2 prev = center + startVec;
        for (int i = 1; i <= segments; i++)
        {
            float angle = startAngle + step * i;
            var next = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            destination.Add(new Line(prev, next));
            prev = next;
        }
    }

    private static float Cross(in Vector2 a, in Vector2 b) => a.X * b.Y - a.Y * b.X;
}
