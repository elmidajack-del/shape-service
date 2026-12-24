using System.Globalization;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace WebApplication3.Features.Shapes;

public static class ShapeProcessor
{
    private static readonly HashSet<string> BlockedElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "foreignObject", "iframe", "object", "embed", "link", "meta"
    };

    public static (string Clean, BoundingBox BBox) SanitizeSvg(string raw)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        using var reader = XmlReader.Create(new StringReader(raw.Trim()), settings);
        var doc = XDocument.Load(reader, LoadOptions.None);
        var root = doc.Root ?? throw new ArgumentException("Invalid SVG document.");
        // Strip any background color style on the root <svg>
        var styleAttr = root.Attribute("style");
        if (styleAttr is not null && styleAttr.Value.Contains("background", StringComparison.OrdinalIgnoreCase))
        {
            var cleaned = string.Join(';',
                styleAttr.Value.Split(';', StringSplitOptions.RemoveEmptyEntries)
                    .Where(rule => !rule.TrimStart().StartsWith("background", StringComparison.OrdinalIgnoreCase)));
            if (string.IsNullOrWhiteSpace(cleaned))
                styleAttr.Remove();
            else
                styleAttr.Value = cleaned;
        }
        if (!root.Name.LocalName.Equals("svg", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Root element must be <svg>.");

        root.Descendants()
            .Where(el => BlockedElements.Contains(el.Name.LocalName))
            .Remove();

        foreach (var el in root.DescendantsAndSelf())
        {
            var attrsToRemove = el.Attributes()
                .Where(a =>
                    a.Name.LocalName.StartsWith("on", StringComparison.OrdinalIgnoreCase) ||
                    (a.Name.LocalName.Equals("href", StringComparison.OrdinalIgnoreCase) &&
                     !a.Value.TrimStart().StartsWith('#')))
                .ToList();

            foreach (var attr in attrsToRemove)
                attr.Remove();
        }

        var bbox = ParseViewBox(root.Attribute("viewBox")?.Value);
        return (doc.ToString(SaveOptions.DisableFormatting), bbox);
    }

    private static BoundingBox ParseViewBox(string? viewBox)
    {
        if (string.IsNullOrWhiteSpace(viewBox))
            return new BoundingBox(0, 0, 100, 100);

        var parts = viewBox.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 4 &&
            double.TryParse(parts[0], CultureInfo.InvariantCulture, out var x) &&
            double.TryParse(parts[1], CultureInfo.InvariantCulture, out var y) &&
            double.TryParse(parts[2], CultureInfo.InvariantCulture, out var w) &&
            double.TryParse(parts[3], CultureInfo.InvariantCulture, out var h) &&
            double.IsFinite(x) && double.IsFinite(y) && double.IsFinite(w) && double.IsFinite(h))
        {
            return new BoundingBox(x, y, x + w, y + h);
        }

        throw new ArgumentException("Invalid SVG viewBox dimensions.");
    }

    public static (string Clean, BoundingBox BBox) ParseGeoJsonPolygon(string raw)
    {
        using var doc = JsonDocument.Parse(raw);
        var root = doc.RootElement;

        var geometry = root.TryGetProperty("type", out var typeProp) ? typeProp.GetString() switch
        {
            "Feature" => root.GetProperty("geometry"),
            "FeatureCollection" => root.GetProperty("features")[0].GetProperty("geometry"),
            _ => root
        } : throw new ArgumentException("Missing GeoJSON 'type' property.");

        var geomType = geometry.GetProperty("type").GetString();
        if (geomType is not ("Polygon" or "MultiPolygon"))
            throw new ArgumentException("GeoJSON must contain a Polygon or MultiPolygon geometry.");

        double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
        var count = 0;

        void Collect(JsonElement node)
        {
            if (node.ValueKind != JsonValueKind.Array) return;
            if (node.GetArrayLength() >= 2 &&
                node[0].ValueKind == JsonValueKind.Number &&
                node[1].ValueKind == JsonValueKind.Number)
            {
                var x = node[0].GetDouble();
                var y = node[1].GetDouble();
                if (x < minX) minX = x;
                if (y < minY) minY = y;
                if (x > maxX) maxX = x;
                if (y > maxY) maxY = y;
                count++;
                return;
            }
            foreach (var item in node.EnumerateArray())
                Collect(item);
        }

        Collect(geometry.GetProperty("coordinates"));
        if (count < 3)
            throw new ArgumentException("Polygon requires at least 3 coordinates.");

        var normalized = JsonSerializer.Serialize(new
        {
            type = "Feature",
            geometry,
            properties = new { }
        });

        return (normalized, new BoundingBox(minX, minY, maxX, maxY));
    }
}