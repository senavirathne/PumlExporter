using System.Xml.Linq;

namespace PumlExporter;

/// <summary>Shows what changed between two SVG renderings of a PlantUML class diagram.</summary>
public static class ChangeHighlighter
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    private const string NewClassFill = "#C5CECE";
    private const string MutedTextFill = "#383838";
    private const string DefaultFontSize = "14";
    private const string MutedFontSize = "12";

    /// <summary>
    /// Returns a copy of <paramref name="after"/> in which classes missing from <paramref name="before"/> are filled,
    /// text that is new to its class keeps its style, and all other text is muted.
    /// </summary>
    /// <exception cref="ArgumentException">A diagram contains no PlantUML classes.</exception>
    public static XDocument Highlight(XDocument before, XDocument after)
    {
        var textsBefore = Entities(before, nameof(before))
            .GroupBy(entity => entity.Name)
            .ToDictionary(
                sameName => sameName.Key,
                sameName => sameName.SelectMany(entity => entity.Texts).Select(text => text.Value).ToHashSet());

        var result = new XDocument(after);
        var changedTexts = new HashSet<XElement>();
        foreach (var entity in Entities(result, nameof(after)))
        {
            if (textsBefore.TryGetValue(entity.Name, out var known))
            {
                changedTexts.UnionWith(entity.Texts.Where(text => !known.Contains(text.Value)));
            }
            else
            {
                entity.Box?.SetAttributeValue("fill", NewClassFill);
                changedTexts.UnionWith(entity.Texts);
            }
        }

        foreach (var text in result.Descendants(Svg + "text").Except(changedTexts).ToList())
        {
            Mute(text);
        }

        return result;
    }

    private static void Mute(XElement text)
    {
        text.SetAttributeValue("fill", MutedTextFill);
        if ((string?)text.Attribute("font-size") == DefaultFontSize)
        {
            text.SetAttributeValue("font-size", MutedFontSize);
        }
    }

    private static List<Entity> Entities(XDocument diagram, string paramName)
    {
        var entities = Entity.FindAll(diagram).ToList();
        return entities.Count > 0
            ? entities
            : throw new ArgumentException("No PlantUML classes found in the SVG.", paramName);
    }

    /// <summary>A class, interface or other entity as PlantUML draws it in SVG.</summary>
    private sealed record Entity(string Name, XElement Group)
    {
        /// <summary>The outline. Later rects in the group are icons, such as private-member markers.</summary>
        public XElement? Box => Group.Element(Svg + "rect");

        public IEnumerable<XElement> Texts => Group.Descendants(Svg + "text");

        public static IEnumerable<Entity> FindAll(XDocument diagram) =>
            from g in diagram.Descendants(Svg + "g")
            let name = NameOf(g)
            where name is not null
            select new Entity(name, g);

        // Older PlantUML releases write id="elem_<name>". Newer ones keep the name in a data attribute
        // and generate ids such as "ent0002", which differ between renderings.
        private static string? NameOf(XElement group)
        {
            var name = (string?)group.Attribute("data-qualified-name") ?? (string?)group.Attribute("data-entity");
            if (name is not null)
            {
                return name;
            }

            var id = (string?)group.Attribute("id");
            return id is not null && id.StartsWith("elem_", StringComparison.Ordinal) ? id["elem_".Length..] : null;
        }
    }
}
