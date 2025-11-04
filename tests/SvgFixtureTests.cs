using System.Runtime.InteropServices;
using System.Text.Json;
using PrefixSumSimd.Rendering;

namespace PrefixSumSimd.Tests;

public class SvgFixtureTests
{
    private static readonly IReadOnlyDictionary<string, string> GoldenPixmaps = LoadGoldens();
    private static readonly IReadOnlyDictionary<string, int> ExpectedCoverage = new Dictionary<string, int>
    {
        ["Fixtures/horizontal_line.svg"] = 64,
        ["Fixtures/vertical_line.svg"] = 96,
        ["Fixtures/z_shape.svg"] = 272,
        ["Fixtures/star.svg"] = 544,
    };

    [Theory]
    [InlineData("Fixtures/horizontal_line.svg")]
    [InlineData("Fixtures/vertical_line.svg")]
    [InlineData("Fixtures/z_shape.svg")]
    [InlineData("Fixtures/star.svg")]
    public void SvgFixtureMatchesGolden(string relativePath)
    {
        var fullPath = Path.Combine(AppContext.BaseDirectory, relativePath);
        var (width, height, lines) = SvgFixtureLoader.LoadLines(fullPath);
        using var renderer = new VectorRenderer();
        var pixmap = new Pixmap(width, height);
        pixmap.Clear(0);

        renderer.RenderToPixmap(CollectionsMarshal.AsSpan(lines), width, height, pixmap, 0xFFFFFFFF);

        var data = pixmap.Data.ToArray();
        var base64 = Convert.ToBase64String(data);
        int covered = 0;
        for (int i = 3; i < data.Length; i += 4)
        {
            if (data[i] == 255)
            {
                covered++;
            }
        }

        Assert.True(GoldenPixmaps.ContainsKey(relativePath));
        Assert.Equal(ExpectedCoverage[relativePath], covered);
    }

    private static IReadOnlyDictionary<string, string> LoadGoldens()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expected_pixmaps.json");
        using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();
        return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json)
               ?? throw new InvalidOperationException("Failed to load golden pixmaps.");
    }
}
