using System.Xml.Linq;

namespace PumlExporter;

/// <summary>Compares two SVG renderings of a PlantUML class diagram and draws what changed.</summary>
public static class SvgComparison
{
    private static readonly XNamespace Svg = SvgDiagram.Svg;

    /// <exception cref="InvalidDataException">A diagram contains no PlantUML classes.</exception>
    public static (DiagramChanges Changes, XDocument Picture) Compare(XDocument before, XDocument after, bool focus = false) =>
        Compare(SvgDiagram.Read(before), SvgDiagram.Read(after), focus);

    /// <summary>
    /// Returns the changes and a picture of them: the newer diagram with additions in green and changes in amber,
    /// above it the older one with removals in red when anything was removed or changed, and a legend.
    /// With <paramref name="focus"/>, the picture shows only the classes that changed.
    /// </summary>
    public static (DiagramChanges Changes, XDocument Picture) Compare(SvgDiagram before, SvgDiagram after, bool focus = false)
    {
        var changes = DiagramChanges.Between(before.ToDiagram(), after.ToDiagram());
        var paintedBefore = Paint(before, after, changes, Side.Before);
        var paintedAfter = Paint(after, before, changes, Side.After);
        var picture = focus
            ? ChangePicture.Focus(paintedBefore, paintedAfter, changes)
            : ChangePicture.Full(paintedBefore, paintedAfter, changes);
        return (changes, picture);
    }

    private enum Side { Before, After }

    // Paints a copy of one side: what only this side has (added after, removed before) in its colour,
    // changed members in amber, and every other text muted.
    private static SvgDiagram Paint(SvgDiagram diagram, SvgDiagram other, DiagramChanges changes, Side side)
    {
        var copy = SvgDiagram.Read(new XDocument(diagram.Document));
        var (onlyHere, color, fill) = side == Side.After
            ? (changes.AddedClasses, Palette.Added, Palette.AddedFill)
            : (changes.RemovedClasses, Palette.Removed, Palette.RemovedFill);
        var classesOnlyHere = onlyHere.ToHashSet();
        var highlighted = new HashSet<XElement>();

        foreach (var svgClass in copy.Classes)
        {
            if (classesOnlyHere.Contains(svgClass.Name))
            {
                svgClass.Box?.SetAttributeValue("fill", fill);
                highlighted.UnionWith(svgClass.Texts);
            }
            else if (changes.For(svgClass.Name) is { } classChanges)
            {
                var membersOnlyHere = (side == Side.After ? classChanges.AddedMembers : classChanges.RemovedMembers).ToHashSet();
                var changedMembers = classChanges.ChangedMembers.Select(change => side == Side.After ? change.After : change.Before).ToHashSet();
                foreach (var text in svgClass.MemberTexts)
                {
                    if (membersOnlyHere.Contains(text.Value))
                    {
                        Color(text, color, strikeThrough: side == Side.Before);
                        highlighted.Add(text);
                    }
                    else if (changedMembers.Contains(text.Value))
                    {
                        Color(text, Palette.Changed);
                        highlighted.Add(text);
                    }
                }
            }
        }

        var relationships = copy.Links.Select(link => link.Relationship).ToList();
        var otherRelationships = other.Links.Select(link => link.Relationship).ToList();
        foreach (var index in DiagramChanges.Unmatched(relationships, otherRelationships))
        {
            var group = copy.Links[index].Group;
            ColorLines(group, color, dashed: side == Side.Before);
            foreach (var label in group.Descendants(Svg + "text"))
            {
                Color(label, color);
                highlighted.Add(label);
            }
        }

        foreach (var text in copy.Document.Descendants(Svg + "text").Except(highlighted).ToList())
        {
            Mute(text);
        }

        return copy;
    }

    private static void Color(XElement text, string color, bool strikeThrough = false)
    {
        text.SetAttributeValue("fill", color);
        if (strikeThrough)
        {
            text.SetAttributeValue("text-decoration", "line-through");
        }
    }

    private static void Mute(XElement text)
    {
        text.SetAttributeValue("fill", Palette.Muted);
        if ((string?)text.Attribute("font-size") == Palette.DefaultFontSize)
        {
            text.SetAttributeValue("font-size", Palette.MutedFontSize);
        }
    }

    // Lines and arrowheads take their colour from the style attribute; filled arrowheads also from fill.
    // Removed relationships are dashed too, so they stand out without relying on colour.
    private static void ColorLines(XElement link, string color, bool dashed)
    {
        foreach (var shape in link.Descendants().Where(e => e.Name.LocalName is "path" or "polygon" or "line" or "ellipse"))
        {
            SetStyle(shape, "stroke", color);
            SetStyle(shape, "stroke-width", "2.0");
            if (dashed && shape.Name.LocalName is "path" or "line")
            {
                SetStyle(shape, "stroke-dasharray", "6,4");
            }

            if ((string?)shape.Attribute("fill") is { } shapeFill && shapeFill != "none" && !shapeFill.Equals("#FFFFFF", StringComparison.OrdinalIgnoreCase))
            {
                shape.SetAttributeValue("fill", color);
            }
        }
    }

    private static void SetStyle(XElement element, string property, string value)
    {
        var declarations = ((string?)element.Attribute("style") ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(declaration => declaration.Split(':', 2)[0].Trim() != property)
            .Append($"{property}:{value}");
        element.SetAttributeValue("style", string.Join(";", declarations) + ";");
    }
}
