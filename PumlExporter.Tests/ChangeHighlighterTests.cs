using System.Xml.Linq;

namespace PumlExporter.Tests;

public class ChangeHighlighterTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private static readonly (string? Fill, string? FontSize) AsDrawn = ("#000000", "14");
    private static readonly (string? Fill, string? FontSize) Muted = ("#383838", "12");

    [Fact]
    public void Fills_the_box_of_a_new_class()
    {
        var result = ChangeHighlighter.Highlight(
            Diagram(Class("A")),
            Diagram(Class("A"), Class("B")));

        Assert.Equal("#F1F1F1", BoxFill(result, "elem_A"));
        Assert.Equal("#C5CECE", BoxFill(result, "elem_B"));
    }

    [Fact]
    public void Keeps_icons_and_text_of_a_new_class_as_drawn()
    {
        var newClass = $"""<g id="elem_B">{Box}{Text("«static»", fontSize: 12)}{Text("B")}{PrivateIcon}{Text("Run()")}</g>""";

        var result = ChangeHighlighter.Highlight(Diagram(Class("A")), Diagram(Class("A"), newClass));

        var b = Group(result, "elem_B");
        Assert.Equal("none", (string?)b.Elements(Svg + "rect").Last().Attribute("fill"));
        Assert.Equal(("#000000", "12"), StyleOf(b, "«static»"));
        Assert.Equal(AsDrawn, StyleOf(b, "B"));
        Assert.Equal(AsDrawn, StyleOf(b, "Run()"));
    }

    [Fact]
    public void Mutes_text_of_an_unchanged_class()
    {
        var result = ChangeHighlighter.Highlight(
            Diagram(Class("A", "Run()")),
            Diagram(Class("A", "Run()")));

        Assert.Equal("#F1F1F1", BoxFill(result, "elem_A"));
        Assert.Equal(Muted, StyleOf(result, "A"));
        Assert.Equal(Muted, StyleOf(result, "Run()"));
    }

    [Fact]
    public void Keeps_a_new_member_as_drawn()
    {
        var result = ChangeHighlighter.Highlight(
            Diagram(Class("A", "Run()")),
            Diagram(Class("A", "Run()", "Stop()")));

        Assert.Equal(Muted, StyleOf(result, "Run()"));
        Assert.Equal(AsDrawn, StyleOf(result, "Stop()"));
    }

    [Fact]
    public void Compares_members_within_their_own_class()
    {
        var result = ChangeHighlighter.Highlight(
            Diagram(Class("A", "Run()"), Class("B")),
            Diagram(Class("A", "Run()"), Class("B", "Run()")));

        Assert.Equal(Muted, StyleOf(Group(result, "elem_A"), "Run()"));
        Assert.Equal(AsDrawn, StyleOf(Group(result, "elem_B"), "Run()"));
    }

    [Fact]
    public void Mutes_text_outside_classes()
    {
        var link = $"""<g id="link_A_B">{Text("uses", fontSize: 13)}</g>""";

        var result = ChangeHighlighter.Highlight(
            Diagram(Class("A"), Class("B")),
            Diagram(Class("A"), Class("B"), link));

        Assert.Equal(("#383838", "13"), StyleOf(result, "uses"));
    }

    [Theory]
    [InlineData("data-qualified-name")]
    [InlineData("data-entity")]
    public void Matches_classes_by_name_in_newer_plantuml_output(string nameAttribute)
    {
        string Entity(string id, string name) =>
            $"""<g class="entity" {nameAttribute}="{name}" id="{id}">{Box}{Text(name)}</g>""";

        var result = ChangeHighlighter.Highlight(
            Diagram(Entity("ent0002", "A")),
            Diagram(Entity("ent0002", "B"), Entity("ent0003", "A")));

        Assert.Equal("#C5CECE", BoxFill(result, "ent0002"));
        Assert.Equal("#F1F1F1", BoxFill(result, "ent0003"));
        Assert.Equal(Muted, StyleOf(result, "A"));
    }

    [Fact]
    public void Leaves_the_inputs_unchanged()
    {
        var before = Diagram(Class("A", "Run()"));
        var after = Diagram(Class("A", "Run()"), Class("B"));
        var beforeXml = before.ToString();
        var afterXml = after.ToString();

        ChangeHighlighter.Highlight(before, after);

        Assert.Equal(beforeXml, before.ToString());
        Assert.Equal(afterXml, after.ToString());
    }

    [Fact]
    public void Rejects_a_diagram_without_classes()
    {
        var notAClassDiagram = Diagram("""<rect fill="#FFFFFF"/>""");

        Assert.Throws<ArgumentException>("before", () => ChangeHighlighter.Highlight(notAClassDiagram, Diagram(Class("A"))));
        Assert.Throws<ArgumentException>("after", () => ChangeHighlighter.Highlight(Diagram(Class("A")), notAClassDiagram));
    }

    [Fact]
    public void Highlights_the_axon_sample()
    {
        var result = ChangeHighlighter.Highlight(Sample("axon-before.svg"), Sample("axon-after.svg"));

        var filledClasses = result.Descendants(Svg + "g")
            .Where(g => (string?)g.Element(Svg + "rect")?.Attribute("fill") == "#C5CECE")
            .Select(g => (string?)g.Attribute("id"));
        Assert.Equal(
            new string?[] { "elem_WrappedDuplicateCommandHandlerCallbackResolver", "elem_WrappedCommandHandlerCallback", "elem_Unit" },
            filledClasses);

        var commandBus = Group(result, "elem_ICommandBus");
        Assert.Equal(AsDrawn, StyleOf(commandBus, "SubscribeAsync(commandName:string, handler:MessageHandler<ICommandMessage<object>>) : Task<IAsyncDisposable>"));
        Assert.Equal(Muted, StyleOf(commandBus, "DispatchAsync(command:ICommandMessage<object>) : Task"));
    }

    private static string Box => """<rect fill="#F1F1F1" height="40" width="100" x="0" y="0"/>""";

    private static string PrivateIcon => """<rect fill="none" height="6" width="6" x="4" y="30"/>""";

    private static XDocument Diagram(params string[] elements) =>
        XDocument.Parse($"""<svg xmlns="{Svg.NamespaceName}"><g>{string.Concat(elements)}</g></svg>""");

    // A class as older PlantUML releases draw it (see samples/axon-*.svg).
    private static string Class(string name, params string[] members) =>
        $"""<g id="elem_{name}">{Box}{Text(name)}{string.Concat(members.Select(m => Text(m)))}</g>""";

    private static string Text(string content, int fontSize = 14) =>
        $"""<text fill="#000000" font-size="{fontSize}">{content}</text>""";

    private static XDocument Sample(string fileName) =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, "samples", fileName), LoadOptions.PreserveWhitespace);

    private static XElement Group(XContainer diagram, string id) =>
        diagram.Descendants(Svg + "g").Single(g => (string?)g.Attribute("id") == id);

    private static string? BoxFill(XContainer diagram, string groupId) =>
        (string?)Group(diagram, groupId).Element(Svg + "rect")?.Attribute("fill");

    private static (string? Fill, string? FontSize) StyleOf(XContainer container, string content)
    {
        var text = container.Descendants(Svg + "text").Single(t => t.Value == content);
        return ((string?)text.Attribute("fill"), (string?)text.Attribute("font-size"));
    }
}
