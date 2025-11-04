using PrefixSumSimd.Geometry;
using PrefixSumSimd.Tiling;

namespace PrefixSumSimd.Rendering;

public static class TileCoverageIntegrator
{
    public static void Compute(ReadOnlySpan<Line> lines, Span<byte> coverage, Span<float> rowCarry)
    {
        Span<float> location = stackalloc float[Tile.Width * Tile.Height];
        Span<float> accumulated = stackalloc float[Tile.Height];

        for (int row = 0; row < Tile.Height; row++)
        {
            float carry = rowCarry[row];
            accumulated[row] = carry;
            location.Slice(row * Tile.Width, Tile.Width).Fill(carry);
        }

        foreach (ref readonly var line in lines)
        {
            ProcessLine(line, location, accumulated);
        }

        // Debug: inspect specific scenario
        ConvertToCoverage(location, coverage);

        for (int row = 0; row < Tile.Height; row++)
        {
            rowCarry[row] = accumulated[row];
        }
    }

    private static void ProcessLine(in Line line, Span<float> location, Span<float> accumulated)
    {
        var p0 = line.P0;
        var p1 = line.P1;

        if (MathF.Abs(p0.Y - p1.Y) < 1e-6f)
        {
            return;
        }

        bool upwards = p0.Y < p1.Y;
        float sign = upwards ? 1f : -1f;

        float lineTopY = upwards ? p0.Y : p1.Y;
        float lineTopX = upwards ? p0.X : p1.X;
        float lineBottomY = upwards ? p1.Y : p0.Y;
        float lineBottomX = upwards ? p1.X : p0.X;

        float dx = lineBottomX - lineTopX;
        float dy = lineBottomY - lineTopY;

        float ySlope = MathF.Abs(dx) < 1e-6f ? float.PositiveInfinity : dy / dx;
        float xSlope = float.IsInfinity(ySlope) ? 0f : 1f / ySlope;

        Span<float> columnAccumulator = stackalloc float[Tile.Height];
        columnAccumulator.Clear();

        for (int col = 0; col < Tile.Width; col++)
        {
            float pxLeftX = col;
            float pxRightX = col + 1f;

            for (int row = 0; row < Tile.Height; row++)
            {
                float pxTopY = row;
                float pxBottomY = row + 1f;

                float ymin = MathF.Max(lineTopY, pxTopY);
                float ymax = MathF.Min(lineBottomY, pxBottomY);
                if (ymax <= ymin)
                {
                    continue;
                }

                float linePxLeftY = IntersectY(lineTopX, lineTopY, ySlope, pxLeftX, ymin, ymax);
                float linePxRightY = IntersectY(lineTopX, lineTopY, ySlope, pxRightX, ymin, ymax);
                float deltaY = linePxRightY - linePxLeftY;
                float h = MathF.Abs(deltaY);

                float linePxLeftX = float.IsInfinity(xSlope)
                    ? lineTopX
                    : (linePxLeftY - lineTopY) * xSlope + lineTopX;
                float linePxRightX = float.IsInfinity(xSlope)
                    ? lineTopX
                    : (linePxRightY - lineTopY) * xSlope + lineTopX;

                if (float.IsNaN(linePxLeftX))
                {
                    linePxLeftX = lineTopX;
                }

                if (float.IsNaN(linePxRightX))
                {
                    linePxRightX = lineTopX;
                }

                float areaContribution = 0.5f * h * ((2f * pxRightX) - linePxRightX - linePxLeftX);
                float prefixValue = columnAccumulator[row];

                int idx = row * Tile.Width + col;
                location[idx] += areaContribution * sign + prefixValue;
                columnAccumulator[row] = prefixValue + deltaY * sign;
            }
        }

        for (int row = 0; row < Tile.Height; row++)
        {
            accumulated[row] += columnAccumulator[row];
        }
    }

    private static float IntersectY(float lineTopX, float lineTopY, float ySlope, float boundaryX, float min, float max)
    {
        if (float.IsInfinity(ySlope))
        {
            return min;
        }

        float value = lineTopY + (boundaryX - lineTopX) * ySlope;

        if (float.IsNaN(value))
        {
            return min;
        }

        if (value < min)
        {
            return min;
        }

        if (value > max)
        {
            return max;
        }

        return value;
    }

    private static void ConvertToCoverage(ReadOnlySpan<float> location, Span<byte> coverage)
    {
        for (int i = 0; i < location.Length; i++)
        {
            float value = MathF.Abs(location[i]);
            float clamped = MathF.Min(1f, value);
            coverage[i] = (byte)MathF.Round(clamped * 255f);
        }
    }

}
