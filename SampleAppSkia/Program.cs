using SkiaSharp;

const int canvasWidth = 256;
const int canvasHeight = 256;

using var surface = SKSurface.Create(new SKImageInfo(canvasWidth, canvasHeight, SKColorType.Rgba8888));
var canvas = surface.Canvas;

canvas.Clear(new SKColor(0x20, 0x20, 0x20, 0xFF));

using var strokePaint = new SKPaint
{
    Color = new SKColor(0x44, 0x44, 0xFF, 0xFF),
    StrokeWidth = 2f,
    Style = SKPaintStyle.Stroke,
    IsAntialias = true,
    StrokeCap = SKStrokeCap.Round,
    StrokeJoin = SKStrokeJoin.Round
};

for (int y = 20; y < canvasHeight; y += 30)
{
    canvas.DrawLine(new SKPoint(0, y), new SKPoint(canvasWidth, y), strokePaint);
}

using var starPath = new SKPath();
starPath.MoveTo(128, 20);
starPath.LineTo(168, 120);
starPath.LineTo(248, 120);
starPath.LineTo(184, 176);
starPath.LineTo(208, 256);
starPath.LineTo(128, 208);
starPath.LineTo(48, 256);
starPath.LineTo(72, 176);
starPath.LineTo(8, 120);
starPath.LineTo(88, 120);
starPath.Close();

using var fillPaint = new SKPaint
{
    Color = SKColors.White,
    Style = SKPaintStyle.Fill,
    IsAntialias = true
};

canvas.DrawPath(starPath, fillPaint);

using var image = surface.Snapshot();
using var data = image.Encode(SKEncodedImageFormat.Png, 100);
using var stream = File.OpenWrite("output_skia.png");
data.SaveTo(stream);
