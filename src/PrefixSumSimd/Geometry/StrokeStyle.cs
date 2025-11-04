namespace PrefixSumSimd.Geometry;

public enum StrokeJoin
{
    Miter,
    Bevel,
    Round,
}

public enum StrokeCap
{
    Butt,
    Square,
    Round,
}

public readonly struct StrokeStyle
{
    public StrokeStyle(float width, StrokeJoin join, StrokeCap cap)
    {
        Width = width;
        Join = join;
        Cap = cap;
    }

    public float Width { get; }
    public StrokeJoin Join { get; }
    public StrokeCap Cap { get; }
}
