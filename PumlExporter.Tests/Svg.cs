using System.Xml.Linq;

namespace PumlExporter.Tests;

/// <summary>Builds small SVGs shaped like PlantUML's output, and reads the parts the tests check.</summary>
internal static class Svg
{
    public static readonly XNamespace Ns = "http://www.w3.org/2000/svg";

    public static XDocument Diagram(params string[] elements) =>
        XDocument.Parse(
            $"""<svg xmlns="{Ns.NamespaceName}" width="400px" height="300px" viewBox="0 0 400 300"><defs/><g>{string.Concat(elements)}</g></svg>""");

    /// <summary>A class as older PlantUML releases draw it: id="elem_Name", then box, title and member lines.</summary>
    public static string Class(string name, params string[] members) =>
        $"""<!--class {name}--><g id="elem_{name}">{Box}{Text(name)}{string.Concat(members.Select(member => Text(member)))}</g>""";

    /// <summary>A relationship as older PlantUML releases draw it, named by the comment before it.</summary>
    public static string Link(string from, string to, string? label = null, bool reverse = true) =>
        $"""<!--{(reverse ? "reverse " : "")}link {from} to {to}--><g id="link_{from}_{to}"><path d="M0,0 L10,10" fill="none" id="{from}-backto-{to}" style="stroke:#181818;stroke-width:1.0;"/><polygon fill="none" points="0,0,5,5,0,10" style="stroke:#181818;stroke-width:1.0;"/>{(label is null ? "" : Text(label, fontSize: 13))}</g>""";

    public static string Box => """<rect fill="#F1F1F1" height="40" rx="2.5" ry="2.5" style="stroke:#181818;stroke-width:0.5;" width="100" x="10" y="10"/>""";

    public static string PrivateIcon => """<rect fill="none" height="6" style="stroke:#C82930;stroke-width:1.0;" width="6" x="14" y="30"/>""";

    public static string Text(string content, int fontSize = 14) =>
        $"""<text fill="#000000" font-size="{fontSize}" x="20" y="25">{new XText(content)}</text>""";

    public static XElement Group(XContainer container, string id) =>
        container.Descendants(Ns + "g").Single(g => (string?)g.Attribute("id") == id);

    public static string? BoxFill(XContainer container, string groupId) =>
        (string?)Group(container, groupId).Element(Ns + "rect")?.Attribute("fill");

    public static XElement TextElement(XContainer container, string content) =>
        container.Descendants(Ns + "text").Single(text => text.Value == content);

    public static (string? Fill, string? FontSize) StyleOf(XContainer container, string content)
    {
        var text = TextElement(container, content);
        return ((string?)text.Attribute("fill"), (string?)text.Attribute("font-size"));
    }

    public static string? StyleProperty(XElement element, string property) =>
        ((string?)element.Attribute("style") ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(declaration => declaration.Split(':', 2))
            .Where(pair => pair.Length == 2 && pair[0].Trim() == property)
            .Select(pair => pair[1].Trim())
            .LastOrDefault();

    public static XDocument Sample(string fileName) =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, "samples", fileName), LoadOptions.PreserveWhitespace);
}
