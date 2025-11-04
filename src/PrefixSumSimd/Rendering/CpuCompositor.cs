using System.Buffers;

namespace PrefixSumSimd.Rendering;

public sealed class CpuCompositor
{
    public void Composite(ReadOnlySpan<RenderCommand> commands, StripSnapshot snapshot, Pixmap target, uint defaultColor)
    {
        var strips = snapshot.GetStripsSpan();
        var alpha = snapshot.GetAlphaSpan();

        var rowTail = ArrayPool<int>.Shared.Rent(target.Height);
        var rowActive = ArrayPool<bool>.Shared.Rent(target.Height);
        try
        {
            rowTail.AsSpan(0, target.Height).Fill(0);
            rowActive.AsSpan(0, target.Height).Fill(false);

            foreach (ref readonly var command in commands)
            {
                rowTail.AsSpan(0, target.Height).Fill(0);
                rowActive.AsSpan(0, target.Height).Fill(false);

                if (command.StripCount == 0)
                {
                    continue;
                }

                var slice = strips.Slice(command.StripOffset, command.StripCount);
                var color = command.Color != 0 ? command.Color : defaultColor;
                foreach (ref readonly var strip in slice)
                {
                    if (strip.WidthPixels == 0)
                    {
                        continue;
                    }

                    int row = strip.Y;
                    if ((uint)row >= (uint)target.Height)
                    {
                        continue;
                    }

                    int rowEnd = strip.X + strip.WidthPixels;
                    bool hasPrevious = rowActive[row];
                    int previousEnd = rowTail[row];

                    if (!hasPrevious)
                    {
                        rowActive[row] = true;
                    }
                    else if (strip.FillGap && previousEnd < strip.X)
                    {
                        target.FillSpan(previousEnd, row, strip.X - previousEnd, color);
                    }

                    var coverage = alpha.Slice(strip.AlphaOffset, strip.WidthPixels);
                    target.BlendSpan(strip.X, row, coverage, color);
                    rowTail[row] = Math.Max(previousEnd, rowEnd);
                }
            }
        }
        finally
        {
            ArrayPool<int>.Shared.Return(rowTail);
            ArrayPool<bool>.Shared.Return(rowActive);
        }
    }
}
