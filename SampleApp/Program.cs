using System.Numerics;
using PrefixSumSimd.Geometry;
using PrefixSumSimd.Rendering;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

var canvas = new Canvas(256, 256);

// Background lines
for (int y = 20; y < 256; y += 30)
{
    canvas.DrawLine(new Vector2(0, y), new Vector2(256, y), width: 2f, color: 0xFF4444FF);
}

// Star path
var star = new PathBuilder();
star.MoveTo(new Vector2(128, 20));
star.LineTo(new Vector2(168, 120));
star.LineTo(new Vector2(248, 120));
star.LineTo(new Vector2(184, 176));
star.LineTo(new Vector2(208, 256));
star.LineTo(new Vector2(128, 208));
star.LineTo(new Vector2(48, 256));
star.LineTo(new Vector2(72, 176));
star.LineTo(new Vector2(8, 120));
star.LineTo(new Vector2(88, 120));
star.ClosePath();
canvas.FillPath(star, color: 0xFFFFFFFF);

using var renderer = new VectorRenderer();
var pixmap = new Pixmap(canvas.Width, canvas.Height);
pixmap.Clear(0xFF202020);

canvas.Render(renderer, pixmap, 0xFFFFFFFF);

var output = pixmap.ToArray();
using var image = Image.LoadPixelData<Rgba32>(output, canvas.Width, canvas.Height);
image.Save("output.png");
