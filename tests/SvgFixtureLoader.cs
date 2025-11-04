using System.Numerics;
using System.Xml.Linq;
using PrefixSumSimd.Geometry;

namespace PrefixSumSimd.Tests;

internal static class SvgFixtureLoader
{
    public static (ushort width, ushort height, List<Line> lines) LoadLines(string path)
    {
        var doc = XDocument.Load(path);
        var svg = doc.Root ?? throw new InvalidOperationException("Invalid SVG file.");

        ushort width = (ushort)ParseFloat(svg.Attribute("width")?.Value, 256);
        ushort height = (ushort)ParseFloat(svg.Attribute("height")?.Value, 256);

        var lines = new List<Line>();
        foreach (var lineElement in svg.Descendants().Where(e => e.Name.LocalName == "line"))
        {
            float x1 = ParseFloat(lineElement.Attribute("x1")?.Value, 0);
            float y1 = ParseFloat(lineElement.Attribute("y1")?.Value, 0);
            float x2 = ParseFloat(lineElement.Attribute("x2")?.Value, 0);
            float y2 = ParseFloat(lineElement.Attribute("y2")?.Value, 0);
            lines.Add(new Line(new Vector2(x1, y1), new Vector2(x2, y2)));
        }

        foreach (var pathElement in svg.Descendants().Where(e => e.Name.LocalName == "path"))
        {
            var d = pathElement.Attribute("d")?.Value;
            if (string.IsNullOrWhiteSpace(d))
            {
                continue;
            }

            ParsePath(d, lines);
        }

        return (width, height, lines);
    }

    private static float ParseFloat(string? value, float fallback) =>
        float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var result)
            ? result
            : fallback;

    private static void ParsePath(string data, List<Line> lines)
    {
        var tokens = TokenizePathData(data);
        if (tokens.Count == 0)
        {
            return;
        }

        Vector2 current = default;
        Vector2 subpathStart = default;

        int index = 0;
        while (index < tokens.Count)
        {
            var token = tokens[index++];
            switch (token)
            {
                case "M":
                    current = new Vector2(
                        float.Parse(tokens[index++], System.Globalization.CultureInfo.InvariantCulture),
                        float.Parse(tokens[index++], System.Globalization.CultureInfo.InvariantCulture));
                    subpathStart = current;
                    break;
                case "L":
                    {
                        var next = new Vector2(
                            float.Parse(tokens[index++], System.Globalization.CultureInfo.InvariantCulture),
                            float.Parse(tokens[index++], System.Globalization.CultureInfo.InvariantCulture));
                        lines.Add(new Line(current, next));
                        current = next;
                        break;
                    }
                case "Z":
                case "z":
                    lines.Add(new Line(current, subpathStart));
                    current = subpathStart;
                    break;
                default:
                    throw new NotSupportedException($"Unsupported SVG path command '{token}'.");
            }
        }
    }

    private static List<string> TokenizePathData(string data)
    {
        var tokens = new List<string>();
        var sb = new System.Text.StringBuilder();
        foreach (char c in data)
        {
            if (char.IsWhiteSpace(c) || c == ',')
            {
                Flush();
            }
            else if (char.IsLetter(c))
            {
                Flush();
                tokens.Add(c.ToString());
            }
            else
            {
                sb.Append(c);
            }
        }
        Flush();
        return tokens;

        void Flush()
        {
            if (sb.Length > 0)
            {
                tokens.Add(sb.ToString());
                sb.Clear();
            }
        }
    }
}
