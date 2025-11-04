using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using PrefixSumSimd.Geometry;
using PrefixSumSimd.Tiling;

namespace PrefixSumSimd.Rendering;

/// <summary>
/// Generates strips and alpha coverage from tiled lines with path-aware caching.
/// </summary>
public sealed class StripGenerator
{
    private readonly Tiles _tiles = new();
    private readonly List<int> _lineScratch = new();
    private readonly Dictionary<ulong, CachedTile> _coverageCache = new();

    public StripStorage Generate(ReadOnlySpan<Line> lines, ushort widthPixels, ushort heightPixels, CommandType commandType = CommandType.Fill, float strokeWidth = 1f)
    {
        var storage = new StripStorage();
        Generate(lines, widthPixels, heightPixels, storage, commandType, strokeWidth);
        return storage;
    }

    public void Generate(ReadOnlySpan<Line> lines, ushort widthPixels, ushort heightPixels, StripStorage storage, CommandType commandType, float strokeWidth)
    {
        ArgumentNullException.ThrowIfNull(storage);
        _ = strokeWidth;
        bool allowFillGaps = commandType == CommandType.Fill;

        _tiles.Generate(lines, widthPixels, heightPixels);
        _tiles.Sort();

        var tileSpan = _tiles.AsSpan();
        if (tileSpan.IsEmpty)
        {
            return;
        }

        storage.BeginGeneration();
        _coverageCache.Clear();

        Span<bool> active = stackalloc bool[Tile.Height];
        Span<int> stripStart = stackalloc int[Tile.Height];
        Span<int> stripEnd = stackalloc int[Tile.Height];
        Span<int> alphaOffsetRow = stackalloc int[Tile.Height];
        Span<bool> fillGapRow = stackalloc bool[Tile.Height];
        Span<byte> coverage = stackalloc byte[Tile.Width * Tile.Height];
        Span<float> rowCarry = stackalloc float[Tile.Height];
        Span<float> insideCarry = stackalloc float[Tile.Height];

        int index = 0;
        while (index < tileSpan.Length)
        {
            ushort row = tileSpan[index].Y;
            int rowY = row * Tile.Height;
            active.Clear();
            rowCarry.Clear();

            while (index < tileSpan.Length && tileSpan[index].Y == row)
            {
                ushort tileX = tileSpan[index].X;
                ushort tileY = tileSpan[index].Y;

                _lineScratch.Clear();
                do
                {
                    var tile = tileSpan[index];
                    int lineIndex = (int)tile.LineIndex;
                    _lineScratch.Add(lineIndex);
                    index++;
                }
                while (index < tileSpan.Length && tileSpan[index].X == tileX && tileSpan[index].Y == tileY);

                rowCarry.CopyTo(insideCarry);
                var tileOrigin = new Vector2(tileX * Tile.Width, tileY * Tile.Height);
                ComputeCoverage(lines, tileOrigin, coverage, tileX, tileY, rowCarry);

                int tileStartX = tileX * Tile.Width;
                int tileEndX = tileStartX + Tile.Width;

                for (int r = 0; r < Tile.Height; r++)
                {
                    int actualY = rowY + r;
                    bool shouldFill = allowFillGaps && MathF.Abs(insideCarry[r]) >= 0.5f;

                    if (!active[r])
                    {
                        stripStart[r] = tileStartX;
                        stripEnd[r] = tileEndX;
                        alphaOffsetRow[r] = storage.AlphaCount;
                        fillGapRow[r] = shouldFill;
                        active[r] = true;
                    }
                    else if (tileStartX > stripEnd[r])
                    {
                        FlushStrip(storage, stripStart[r], stripEnd[r], actualY, alphaOffsetRow[r], fillGapRow[r]);
                        stripStart[r] = tileStartX;
                        stripEnd[r] = tileEndX;
                        alphaOffsetRow[r] = storage.AlphaCount;
                        fillGapRow[r] = shouldFill;
                    }
                    else
                    {
                        stripEnd[r] = Math.Max(stripEnd[r], tileEndX);
                    }

                    var rowCoverage = coverage.Slice(r * Tile.Width, Tile.Width);
                    for (int c = 0; c < Tile.Width; c++)
                    {
                        storage.AddAlpha(rowCoverage[c]);
                    }
                }
            }

            for (int r = 0; r < Tile.Height; r++)
            {
                if (active[r])
                {
                    FlushStrip(storage, stripStart[r], stripEnd[r], rowY + r, alphaOffsetRow[r], fillGapRow[r]);
                }
            }
        }
    }

    private void ComputeCoverage(ReadOnlySpan<Line> allLines, Vector2 tileOrigin, Span<byte> coverage, ushort tileX, ushort tileY, Span<float> rowCarry)
    {
        int count = _lineScratch.Count;
        if (count == 0)
        {
            coverage.Clear();
            return;
        }

        if (count <= 32)
        {
            Span<Line> tileLines = stackalloc Line[count];
            int written = 0;
            for (int i = 0; i < count; i++)
            {
                var src = allLines[_lineScratch[i]];
                if (ClipLineToTile(src.P0 - tileOrigin, src.P1 - tileOrigin, out var clipped))
                {
                    tileLines[written++] = clipped;
                }
            }

            ProcessCoverage(tileLines[..written], coverage, rowCarry, tileX, tileY);
        }
        else
        {
            var rented = ArrayPool<Line>.Shared.Rent(count);
            try
            {
                var tileLines = rented.AsSpan(0, count);
                int written = 0;
                for (int i = 0; i < count; i++)
                {
                    var src = allLines[_lineScratch[i]];
                    if (ClipLineToTile(src.P0 - tileOrigin, src.P1 - tileOrigin, out var clipped))
                    {
                        tileLines[written++] = clipped;
                    }
                }

                ProcessCoverage(tileLines[..written], coverage, rowCarry, tileX, tileY);
            }
            finally
            {
                ArrayPool<Line>.Shared.Return(rented);
            }
        }
    }

    private static void FlushStrip(StripStorage storage, int startX, int endX, int rowY, int alphaOffset, bool fillGap)
    {
        if (endX <= startX)
        {
            return;
        }

        int width = endX - startX;
        var strip = Strip.Create(startX, rowY, width, alphaOffset, fillGap);
        if (strip.WidthPixels > 0)
        {
            storage.AddStrip(strip);
        }
    }

    private void ProcessCoverage(ReadOnlySpan<Line> tileLines, Span<byte> coverage, Span<float> rowCarry, ushort tileX, ushort tileY)
    {
        ulong key = ComputeCacheKey(tileX, tileY, tileLines, rowCarry);
        if (_coverageCache.TryGetValue(key, out var cached))
        {
            cached.Coverage.AsSpan().CopyTo(coverage);
            cached.Carry.AsSpan().CopyTo(rowCarry);
            return;
        }

        TileCoverageIntegrator.Compute(tileLines, coverage, rowCarry);

        var cachedCoverage = new byte[coverage.Length];
        coverage.CopyTo(cachedCoverage);
        var cachedCarry = new float[rowCarry.Length];
        rowCarry.CopyTo(cachedCarry);
        _coverageCache[key] = new CachedTile(cachedCoverage, cachedCarry);
    }

    private static bool ClipLineToTile(Vector2 p0, Vector2 p1, out Line clipped)
    {
        const float minX = 0f;
        const float minY = 0f;
        const float maxX = Tile.Width;
        const float maxY = Tile.Height;

        float dx = p1.X - p0.X;
        float dy = p1.Y - p0.Y;
        float t0 = 0f;
        float t1 = 1f;

        static bool Update(float p, float q, ref float t0, ref float t1)
        {
            const float epsilon = 1e-6f;
            if (MathF.Abs(p) < epsilon)
            {
                return q >= 0f;
            }

            float r = q / p;
            if (p < 0f)
            {
                if (r > t1)
                {
                    return false;
                }
                if (r > t0)
                {
                    t0 = r;
                }
            }
            else
            {
                if (r < t0)
                {
                    return false;
                }
                if (r < t1)
                {
                    t1 = r;
                }
            }
            return true;
        }

        if (!Update(-dx, p0.X - minX, ref t0, ref t1))
        {
            clipped = default;
            return false;
        }
        if (!Update(dx, maxX - p0.X, ref t0, ref t1))
        {
            clipped = default;
            return false;
        }
        if (!Update(-dy, p0.Y - minY, ref t0, ref t1))
        {
            clipped = default;
            return false;
        }
        if (!Update(dy, maxY - p0.Y, ref t0, ref t1))
        {
            clipped = default;
            return false;
        }

        if (t1 <= t0)
        {
            clipped = default;
            return false;
        }

        var start = new Vector2(p0.X + t0 * dx, p0.Y + t0 * dy);
        var end = new Vector2(p0.X + t1 * dx, p0.Y + t1 * dy);

        if (Vector2.DistanceSquared(start, end) < 1e-6f)
        {
            clipped = default;
            return false;
        }

        clipped = new Line(start, end);
        return true;
    }

    private static ulong ComputeCacheKey(ushort tileX, ushort tileY, ReadOnlySpan<Line> lines, ReadOnlySpan<float> carry)
    {
        const ulong offset = 1469598103934665603UL;
        const ulong prime = 1099511628211UL;

        ulong hash = offset;
        void Hash(ulong value)
        {
            hash ^= value;
            hash *= prime;
        }

        Hash(tileX);
        Hash(tileY);
        Hash((ulong)lines.Length);
        for (int i = 0; i < lines.Length; i++)
        {
            ref readonly var line = ref lines[i];
            Hash((ulong)BitConverter.SingleToInt32Bits(line.P0.X));
            Hash((ulong)BitConverter.SingleToInt32Bits(line.P0.Y));
            Hash((ulong)BitConverter.SingleToInt32Bits(line.P1.X));
            Hash((ulong)BitConverter.SingleToInt32Bits(line.P1.Y));
        }

        for (int i = 0; i < carry.Length; i++)
        {
            Hash((ulong)BitConverter.SingleToInt32Bits(carry[i]));
        }

        return hash;
    }

    private sealed class CachedTile
    {
        public CachedTile(byte[] coverage, float[] carry)
        {
            Coverage = coverage;
            Carry = carry;
        }

        public byte[] Coverage { get; }
        public float[] Carry { get; }
    }
}
