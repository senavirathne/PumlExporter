using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PumlExporter;

/// <summary>Lays painted diagrams out as one SVG picture with a legend.</summary>
internal static partial class ChangePicture
{
    private static readonly XNamespace Svg = SvgDiagram.Svg;
    private static readonly XNamespace XLink = "http://www.w3.org/1999/xlink";

    private const double Margin = 16;
    private const double LegendWidth = 760;
    private const double LegendHeight = 124;
    private const double TitleHeight = 28;
    private const double TileGap = 24;
    private const double TilePadding = 6;
    private const string Font = "sans-serif";

    /// <summary>The whole newer diagram, and above it the whole older one when anything was removed or changed.</summary>
    public static XDocument Full(SvgDiagram before, SvgDiagram after, DiagramChanges changes)
    {
        var content = new List<XElement> { Legend(changes) };
        var y = Margin + LegendHeight + Margin;
        var width = LegendWidth;

        var panels = new List<(string Name, string Title, SvgDiagram Diagram)>();
        if (ShowsBefore(changes))
        {
            panels.Add(("before", "Before: removed in red, changed in amber", before));
        }

        panels.Add(("after", "After: added in green, changed in amber", after));

        foreach (var (name, title, diagram) in panels)
        {
            var root = diagram.Document.Root!;
            var (minX, minY, panelWidth, panelHeight) = ViewBox(root);
            var nested = new XElement(Svg + "svg",
                new XAttribute("class", "diagram"),
                new XAttribute("x", Number(Margin)),
                new XAttribute("y", Number(TitleHeight)),
                new XAttribute("width", Number(panelWidth)),
                new XAttribute("height", Number(panelHeight)),
                new XAttribute("viewBox", $"{Number(minX)} {Number(minY)} {Number(panelWidth)} {Number(panelHeight)}"),
                root.Nodes());
            if (name == "before")
            {
                PrefixIds(nested, "before-");
            }

            content.Add(new XElement(Svg + "g",
                new XAttribute("class", $"panel {name}"),
                new XAttribute("transform", $"translate(0,{Number(y)})"),
                Label(Margin, 18, title, "#1F2328", fontSize: 16),
                new XElement(Svg + "rect",
                    new XAttribute("x", Number(Margin - 0.5)), new XAttribute("y", Number(TitleHeight - 0.5)),
                    new XAttribute("width", Number(panelWidth + 1)), new XAttribute("height", Number(panelHeight + 1)),
                    new XAttribute("fill", "none"), new XAttribute("stroke", "#D0D7DE")),
                nested));
            y += TitleHeight + panelHeight + Margin;
            width = Math.Max(width, panelWidth);
        }

        return Picture(width + 2 * Margin, y, content);
    }

    /// <summary>Only the classes that changed, each cut out of the diagram, and a list of changed relationships.</summary>
    public static XDocument Focus(SvgDiagram before, SvgDiagram after, DiagramChanges changes)
    {
        var tiles = new List<(string Kind, string Title, string Color, SvgClass Class)>();
        tiles.AddRange(changes.AddedClasses.SelectMany(name => after.Classes.Where(c => c.Name == name).Take(1))
            .Select(c => ("added", $"Added: {c.Name}", Palette.Added, c)));
        foreach (var classChanges in changes.ChangedClasses)
        {
            if (classChanges.RemovedMembers.Count + classChanges.ChangedMembers.Count > 0)
            {
                tiles.AddRange(before.Classes.Where(c => c.Name == classChanges.Name).Take(1)
                    .Select(c => ("changed before", $"Changed: {c.Name} (before)", Palette.Changed, c)));
            }

            tiles.AddRange(after.Classes.Where(c => c.Name == classChanges.Name).Take(1)
                .Select(c => ("changed after", $"Changed: {c.Name} (after)", Palette.Changed, c)));
        }

        tiles.AddRange(changes.RemovedClasses.SelectMany(name => before.Classes.Where(c => c.Name == name).Take(1))
            .Select(c => ("removed", $"Removed: {c.Name}", Palette.Removed, c)));

        var content = new List<XElement> { Defs(before, after), Legend(changes) };
        var placed = tiles.Select(tile => (tile, Bounds: Bounds(tile.Class.Group))).Where(t => t.Bounds is not null).ToList();

        // Rows about as wide as a 16:10 picture of all the tiles would be, and never narrower than the widest tile.
        var area = placed.Sum(t => (Math.Max(t.Bounds!.Value.Width, LabelWidth(t.tile.Title, fontSize: 14)) + TileGap) * (22 + t.Bounds!.Value.Height + TileGap));
        var rowWidth = Math.Max(
            Math.Max(LegendWidth, Math.Sqrt(area * 1.6)),
            placed.Select(t => Math.Max(t.Bounds!.Value.Width, LabelWidth(t.tile.Title, fontSize: 14))).DefaultIfEmpty(0).Max());
        double x = Margin, y = Margin + LegendHeight + Margin, rowHeight = 0, width = LegendWidth;
        foreach (var ((kind, title, color, svgClass), bounds) in placed)
        {
            var (minX, minY, tileWidth, tileHeight) = bounds!.Value;
            var footprint = Math.Max(tileWidth, LabelWidth(title, fontSize: 14));
            if (x > Margin && x + footprint > Margin + rowWidth)
            {
                x = Margin;
                y += rowHeight + TileGap;
                rowHeight = 0;
            }

            var group = new XElement(svgClass.Group);
            foreach (var element in group.DescendantsAndSelf())
            {
                element.Attribute("id")?.Remove();
            }

            content.Add(new XElement(Svg + "g",
                new XAttribute("class", $"tile {kind}"),
                new XAttribute("transform", $"translate({Number(x)},{Number(y)})"),
                Label(0, 15, title, color, fontSize: 14),
                new XElement(Svg + "svg",
                    new XAttribute("y", Number(22)),
                    new XAttribute("width", Number(tileWidth)),
                    new XAttribute("height", Number(tileHeight)),
                    new XAttribute("viewBox", $"{Number(minX)} {Number(minY)} {Number(tileWidth)} {Number(tileHeight)}"),
                    group)));
            x += footprint + TileGap;
            rowHeight = Math.Max(rowHeight, 22 + tileHeight);
            width = Math.Max(width, x - TileGap - Margin);
        }

        y += rowHeight + Margin;
        var relationshipLines = changes.AddedRelationships.Select(r => ($"+ {r}", Palette.Added))
            .Concat(changes.RemovedRelationships.Select(r => ($"− {r}", Palette.Removed)))
            .ToList();
        if (relationshipLines.Count > 0)
        {
            content.Add(new XElement(Svg + "g",
                new XAttribute("class", "relationships"),
                new XAttribute("transform", $"translate({Number(Margin)},{Number(y)})"),
                Label(0, 18, "Relationships", "#1F2328", fontSize: 16),
                relationshipLines.Select((line, i) => Label(0, 44 + i * 20, line.Item1, line.Item2, fontSize: 14))));
            y += 44 + relationshipLines.Count * 20;
        }

        return Picture(width + 2 * Margin, y + Margin, content);
    }

    private static bool ShowsBefore(DiagramChanges changes) =>
        changes.RemovedClasses.Count > 0
        || changes.RemovedRelationships.Count > 0
        || changes.ChangedClasses.Any(c => c.RemovedMembers.Count + c.ChangedMembers.Count > 0);

    private static XDocument Picture(double width, double height, IEnumerable<XElement> content) =>
        new(new XDeclaration("1.0", "utf-8", null),
            new XElement(Svg + "svg",
                new XAttribute(XNamespace.Xmlns + "xlink", XLink.NamespaceName),
                new XAttribute("width", Number(width)),
                new XAttribute("height", Number(height)),
                new XAttribute("viewBox", $"0 0 {Number(width)} {Number(height)}"),
                new XElement(Svg + "rect", new XAttribute("width", "100%"), new XAttribute("height", "100%"), new XAttribute("fill", "#FFFFFF")),
                content));

    private static XElement Legend(DiagramChanges changes)
    {
        var lines = ChangeReport.SummaryLines(changes);
        var keys = new[] { ("Added", Palette.AddedFill, Palette.Added), ("Changed", Palette.ChangedFill, Palette.Changed), ("Removed", Palette.RemovedFill, Palette.Removed), ("Unchanged", "#F1F1F1", Palette.Muted) };

        return new XElement(Svg + "g",
            new XAttribute("class", "legend"),
            new XAttribute("transform", $"translate({Number(Margin)},{Number(Margin)})"),
            Label(0, 22, "What changed", "#1F2328", fontSize: 20),
            keys.Select((key, i) => new XElement(Svg + "g",
                new XElement(Svg + "rect",
                    new XAttribute("x", Number(i * 130)), new XAttribute("y", "36"), new XAttribute("width", "16"), new XAttribute("height", "16"),
                    new XAttribute("rx", "3"), new XAttribute("fill", key.Item2), new XAttribute("stroke", key.Item3)),
                Label(i * 130 + 24, 49, key.Item1, key.Item3, fontSize: 14))),
            lines.Select((line, i) => Label(0, 78 + i * 20, line, "#1F2328", fontSize: 14)));
    }

    // There are no font metrics here; an average sans-serif glyph is a little over half the font size wide.
    private static double LabelWidth(string text, int fontSize) => text.Length * fontSize * 0.6;

    private static XElement Label(double x, double y, string text, string color, int fontSize) =>
        new(Svg + "text",
            new XAttribute("x", Number(x)),
            new XAttribute("y", Number(y)),
            new XAttribute("fill", color),
            new XAttribute("font-family", Font),
            new XAttribute("font-size", fontSize),
            fontSize > 14 ? new XAttribute("font-weight", "bold") : null,
            text);

    // Both diagrams may define gradients or filters; keep one copy of each id.
    private static XElement Defs(SvgDiagram before, SvgDiagram after)
    {
        var definitions = new[] { after, before }
            .SelectMany(diagram => diagram.Document.Root!.Elements(Svg + "defs").Elements())
            .GroupBy(definition => (string?)definition.Attribute("id") ?? Guid.NewGuid().ToString())
            .Select(sameId => sameId.First());
        return new XElement(Svg + "defs", definitions);
    }

    // The area the class box covers, from its rects (box, generic-parameter box, icons), plus some padding.
    private static (double X, double Y, double Width, double Height)? Bounds(XElement group)
    {
        var rects = group.Descendants(Svg + "rect")
            .Select(rect => (X: Coordinate(rect, "x"), Y: Coordinate(rect, "y"), Width: Coordinate(rect, "width"), Height: Coordinate(rect, "height")))
            .Where(rect => rect.Width > 0 && rect.Height > 0)
            .ToList();
        if (rects.Count == 0)
        {
            return null;
        }

        var minX = rects.Min(r => r.X) - TilePadding;
        var minY = rects.Min(r => r.Y) - TilePadding;
        var maxX = rects.Max(r => r.X + r.Width) + TilePadding;
        var maxY = rects.Max(r => r.Y + r.Height) + TilePadding;
        return (minX, minY, maxX - minX, maxY - minY);
    }

    private static (double MinX, double MinY, double Width, double Height) ViewBox(XElement svg)
    {
        var viewBox = ((string?)svg.Attribute("viewBox"))?
            .Split([' ', ','], StringSplitOptions.RemoveEmptyEntries)
            .Select(value => double.Parse(value, CultureInfo.InvariantCulture))
            .ToArray();
        return viewBox is { Length: 4 }
            ? (viewBox[0], viewBox[1], viewBox[2], viewBox[3])
            : (0, 0, Coordinate(svg, "width"), Coordinate(svg, "height"));
    }

    private static double Coordinate(XElement element, string attribute) =>
        double.TryParse(((string?)element.Attribute(attribute))?.Replace("px", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : 0;

    private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // Two copies of a diagram share ids; renaming one copy's ids (and the references to them) keeps them unique.
    private static void PrefixIds(XElement container, string prefix)
    {
        var ids = container.Descendants().Select(e => (string?)e.Attribute("id")).OfType<string>().ToHashSet();
        foreach (var element in container.Descendants())
        {
            foreach (var attribute in element.Attributes())
            {
                if (attribute.Name == "id")
                {
                    attribute.Value = prefix + attribute.Value;
                }
                else if (attribute.Value.Contains('#'))
                {
                    attribute.Value = Reference().Replace(attribute.Value, match =>
                        ids.Contains(match.Groups["id"].Value) ? $"{match.Groups["lead"].Value}#{prefix}{match.Groups["id"].Value}" : match.Value);
                }
            }
        }
    }

    [GeneratedRegex(@"(?<lead>url\(|^)#(?<id>[^)\s]+)")]
    private static partial Regex Reference();
}
