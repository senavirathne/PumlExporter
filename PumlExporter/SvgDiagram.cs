using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PumlExporter;

/// <summary>A PlantUML class diagram rendered as SVG, with the elements that draw each class and relationship.</summary>
public sealed partial class SvgDiagram
{
    public static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    private SvgDiagram(XDocument document, IReadOnlyList<SvgClass> classes, IReadOnlyList<SvgLink> links)
    {
        Document = document;
        Classes = classes;
        Links = links;
    }

    public XDocument Document { get; }

    public IReadOnlyList<SvgClass> Classes { get; }

    public IReadOnlyList<SvgLink> Links { get; }

    /// <exception cref="InvalidDataException">The SVG contains no PlantUML classes.</exception>
    public static SvgDiagram Read(XDocument document)
    {
        var groups = document.Descendants(Svg + "g").ToList();
        var classes = groups
            .Select(group => ClassName(group) is { } name ? new SvgClass(name, group) : null)
            .OfType<SvgClass>()
            .ToList();
        if (classes.Count == 0)
        {
            throw new InvalidDataException("No PlantUML classes found in the SVG.");
        }

        var namesById = classes
            .Where(c => c.Group.Attribute("id") is not null)
            .GroupBy(c => (string)c.Group.Attribute("id")!)
            .ToDictionary(sameId => sameId.Key, sameId => sameId.First().Name);
        var links = groups
            .Select(group => Relationship(group, namesById) is { } relationship ? new SvgLink(relationship, group) : null)
            .OfType<SvgLink>()
            .ToList();

        return new SvgDiagram(document, classes, links);
    }

    public Diagram ToDiagram() =>
        new([.. Classes.Select(c => new DiagramClass(c.Name, [.. c.MemberTexts.Select(text => text.Value)]))],
            [.. Links.Select(link => link.Relationship)]);

    // Older PlantUML releases write id="elem_<name>". Newer ones keep the name in a data attribute
    // and generate ids such as "ent0002", which differ between renderings.
    private static string? ClassName(XElement group)
    {
        var name = (string?)group.Attribute("data-qualified-name") ?? (string?)group.Attribute("data-entity");
        if (name is not null)
        {
            return name;
        }

        var id = (string?)group.Attribute("id");
        return id is not null && id.StartsWith("elem_", StringComparison.Ordinal) ? id["elem_".Length..] : null;
    }

    // Older releases name the two ends in a comment before the link ("reverse link A to B"),
    // newer ones in data-entity-1 and data-entity-2, as names or as the ids of the classes.
    private static Relationship? Relationship(XElement group, IReadOnlyDictionary<string, string> namesById)
    {
        var label = string.Join(" ", group.Descendants(Svg + "text").Select(text => text.Value.Trim()));
        var labelOrNull = label.Length == 0 ? null : label;

        if (group.Attribute("data-entity-1") is { } first && group.Attribute("data-entity-2") is { } second)
        {
            return new Relationship(namesById.GetValueOrDefault(first.Value, first.Value), namesById.GetValueOrDefault(second.Value, second.Value), labelOrNull);
        }

        if ((string?)group.Attribute("id") is not { } id || !id.StartsWith("link_", StringComparison.Ordinal))
        {
            return null;
        }

        var comment = group.NodesBeforeSelf().LastOrDefault(node => node is not XText { Value: var text } || !string.IsNullOrWhiteSpace(text));
        var match = comment is XComment { Value: var value } ? LinkComment().Match(value) : Match.Empty;
        return match.Success ? new Relationship(match.Groups["from"].Value, match.Groups["to"].Value, labelOrNull) : null;
    }

    [GeneratedRegex(@"(?:^|\n)(?:reverse )?link (?<from>.+?) to (?<to>.+?)\s*$")]
    private static partial Regex LinkComment();
}

/// <summary>The group of SVG elements that draws one class.</summary>
public sealed record SvgClass(string Name, XElement Group)
{
    /// <summary>The outline. Later rects in the group are icons, such as private-member markers.</summary>
    public XElement? Box => Group.Element(SvgDiagram.Svg + "rect");

    public IEnumerable<XElement> Texts => Group.Descendants(SvgDiagram.Svg + "text");

    /// <summary>The line that shows the class name.</summary>
    public XElement? Title
    {
        get
        {
            var shortName = Name[(Name.LastIndexOf('.') + 1)..];
            return Texts.FirstOrDefault(text => text.Value == Name || text.Value == shortName) ?? Texts.FirstOrDefault();
        }
    }

    /// <summary>Every text line except the title: generic parameters, stereotypes and members.</summary>
    public IEnumerable<XElement> MemberTexts
    {
        get
        {
            var title = Title;
            return Texts.Where(text => text != title);
        }
    }
}

/// <summary>The group of SVG elements that draws one relationship.</summary>
public sealed record SvgLink(Relationship Relationship, XElement Group);
