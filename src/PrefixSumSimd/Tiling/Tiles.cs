using System.Runtime.InteropServices;
using PrefixSumSimd.Geometry;

namespace PrefixSumSimd.Tiling;

/// <summary>
/// Maintains the list of tiles generated for a set of lines.
/// </summary>
public sealed class Tiles
{
    private readonly List<Tile> _tiles = new();
    private bool _sorted;

    public int Count => _tiles.Count;

    public ReadOnlySpan<Tile> AsSpan()
    {
        if (!_sorted)
        {
            throw new InvalidOperationException("Call Sort() before accessing tiles.");
        }

        return CollectionsMarshal.AsSpan(_tiles);
    }

    public IEnumerable<Tile> Enumerate()
    {
        if (!_sorted)
        {
            throw new InvalidOperationException("Call Sort() before accessing tiles.");
        }

        return _tiles;
    }

    public void Reset()
    {
        _tiles.Clear();
        _sorted = false;
    }

    public void Sort()
    {
        _tiles.Sort();
        _sorted = true;
    }

    public void Generate(ReadOnlySpan<Line> lines, ushort widthPixels, ushort heightPixels)
    {
        Reset();

        if (widthPixels == 0 || heightPixels == 0 || lines.IsEmpty)
        {
            return;
        }

        int tileColumns = (widthPixels + Tile.Width - 1) / Tile.Width;
        int tileRows = (heightPixels + Tile.Height - 1) / Tile.Height;

        for (int lineIdx = 0; lineIdx < lines.Length; lineIdx++)
        {
            ref readonly var line = ref lines[lineIdx];
            var p0 = line.P0;
            var p1 = line.P1;

            float minX = MathF.Min(p0.X, p1.X);
            float maxX = MathF.Max(p0.X, p1.X);
            float minY = MathF.Min(p0.Y, p1.Y);
            float maxY = MathF.Max(p0.Y, p1.Y);

            int tileYStart = Math.Clamp((int)MathF.Floor(minY / Tile.Height), 0, Math.Max(tileRows - 1, 0));
            int tileYEnd = Math.Clamp((int)MathF.Ceiling(maxY / Tile.Height), 0, tileRows);
            tileYEnd = Math.Max(tileYEnd, tileYStart + 1);
            tileYEnd = Math.Min(tileYEnd, tileRows);

            if (MathF.Abs(p0.X - p1.X) < 1e-6f)
            {
                int tileX = Math.Clamp((int)MathF.Floor(p0.X / Tile.Width), 0, Math.Max(tileColumns - 1, 0));

                for (int ty = tileYStart; ty < tileYEnd; ty++)
                {
                    float worldY = ty * Tile.Height;
                    bool winding = worldY >= minY;
                    _tiles.Add(Tile.Create((ushort)tileX, (ushort)ty, (uint)lineIdx, winding));
                }

                continue;
            }

            if (MathF.Abs(p0.Y - p1.Y) < 1e-6f)
            {
                int tileY = Math.Clamp((int)MathF.Floor(p0.Y / Tile.Height), 0, Math.Max(tileRows - 1, 0));
                int tileXStart = Math.Clamp((int)MathF.Floor(minX / Tile.Width), 0, Math.Max(tileColumns - 1, 0));
                int tileXEnd = Math.Clamp((int)MathF.Ceiling(maxX / Tile.Width), 0, tileColumns);
                tileXEnd = Math.Max(tileXEnd, tileXStart + 1);
                tileXEnd = Math.Min(tileXEnd, tileColumns);

                bool windingReference = p0.X < p1.X;
                for (int tx = tileXStart; tx < tileXEnd; tx++)
                {
                    bool winding = windingReference ? tx == tileXStart : tx == tileXEnd - 1;
                    _tiles.Add(Tile.Create((ushort)tx, (ushort)tileY, (uint)lineIdx, winding));
                }

                continue;
            }

            float slope = (p1.X - p0.X) / (p1.Y - p0.Y);

            for (int ty = tileYStart; ty < tileYEnd; ty++)
            {
                float tileTop = ty * Tile.Height;
                float tileBottom = tileTop + Tile.Height;

                float y0 = MathF.Max(tileTop, minY);
                float y1 = MathF.Min(tileBottom, maxY);

                float x0 = p0.X + (y0 - p0.Y) * slope;
                float x1 = p0.X + (y1 - p0.Y) * slope;

                float left = MathF.Max(MathF.Min(x0, x1), minX);
                float right = MathF.Min(MathF.Max(x0, x1), maxX);

                int tileXStart = Math.Clamp((int)MathF.Floor(left / Tile.Width), 0, Math.Max(tileColumns - 1, 0));
                int tileXEnd = Math.Clamp((int)MathF.Ceiling(right / Tile.Width), 0, tileColumns);
                tileXEnd = Math.Max(tileXEnd, tileXStart + 1);
                tileXEnd = Math.Min(tileXEnd, tileColumns);

                bool windingReference = p0.Y < p1.Y ? MathF.Abs(left - minX) < 1e-6f : MathF.Abs(right - maxX) < 1e-6f;

                for (int tx = tileXStart; tx < tileXEnd; tx++)
                {
                    bool winding = windingReference && tx == tileXStart;
                    _tiles.Add(Tile.Create((ushort)tx, (ushort)ty, (uint)lineIdx, winding));
                }
            }
        }
    }
}
