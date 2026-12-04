using System.Xml.Linq;

namespace PumlExporter.Tests;

public class SvgComparisonTests
{
    private static readonly (string? Fill, string? FontSize) AsDrawn = ("#000000", "14");
    private static readonly (string? Fill, string? FontSize) Muted = ("#383838", "12");
    private static readonly (string? Fill, string? FontSize) Added = ("#1A7F37", "14");
    private static readonly (string? Fill, string? FontSize) Changed = ("#9A6700", "14");

    [Fact]
    public void Fills_a_new_class_green()
    {
        var after = After(Svg.Diagram(Svg.Class("A")), Svg.Diagram(Svg.Class("A"), Svg.Class("B")));

        Assert.Equal("#F1F1F1", Svg.BoxFill(after, "elem_A"));
        Assert.Equal("#DAFBE1", Svg.BoxFill(after, "elem_B"));
    }

    [Fact]
    public void Keeps_icons_and_text_of_a_new_class_as_drawn()
    {
        var newClass = $"""<g id="elem_B">{Svg.Box}{Svg.Text("«static»", fontSize: 12)}{Svg.Text("B")}{Svg.PrivateIcon}{Svg.Text("Run()")}</g>""";

        var b = Svg.Group(After(Svg.Diagram(Svg.Class("A")), Svg.Diagram(Svg.Class("A"), newClass)), "elem_B");

        Assert.Equal("none", (string?)b.Elements(Svg.Ns + "rect").Last().Attribute("fill"));
        Assert.Equal(("#000000", "12"), Svg.StyleOf(b, "«static»"));
        Assert.Equal(AsDrawn, Svg.StyleOf(b, "B"));
        Assert.Equal(AsDrawn, Svg.StyleOf(b, "Run()"));
    }

    [Fact]
    public void Mutes_text_of_an_unchanged_class()
    {
        var after = After(Svg.Diagram(Svg.Class("A", "Run()")), Svg.Diagram(Svg.Class("A", "Run()"), Svg.Class("B")));

        Assert.Equal("#F1F1F1", Svg.BoxFill(after, "elem_A"));
        Assert.Equal(Muted, Svg.StyleOf(after, "A"));
        Assert.Equal(Muted, Svg.StyleOf(Svg.Group(after, "elem_A"), "Run()"));
    }

    [Fact]
    public void Colors_new_members_green_and_changed_members_amber()
    {
        var after = After(
            Svg.Diagram(Svg.Class("A", "Run()", "Total : int")),
            Svg.Diagram(Svg.Class("A", "Run()", "Total : decimal", "Stop()")));

        Assert.Equal(Muted, Svg.StyleOf(after, "Run()"));
        Assert.Equal(Changed, Svg.StyleOf(after, "Total : decimal"));
        Assert.Equal(Added, Svg.StyleOf(after, "Stop()"));
    }

    [Fact]
    public void Compares_members_within_their_own_class()
    {
        var after = After(
            Svg.Diagram(Svg.Class("A", "Run()"), Svg.Class("B")),
            Svg.Diagram(Svg.Class("A", "Run()"), Svg.Class("B", "Run()")));

        Assert.Equal(Muted, Svg.StyleOf(Svg.Group(after, "elem_A"), "Run()"));
        Assert.Equal(Added, Svg.StyleOf(Svg.Group(after, "elem_B"), "Run()"));
    }

    [Fact]
    public void Shows_removed_members_struck_through_in_red_and_changed_ones_in_amber_before()
    {
        var before = Before(
            Svg.Diagram(Svg.Class("A", "Run()", "Total : int", "Stop()")),
            Svg.Diagram(Svg.Class("A", "Run()", "Total : decimal")));

        Assert.Equal(Muted, Svg.StyleOf(before, "Run()"));
        Assert.Equal(Changed, Svg.StyleOf(before, "Total : int"));
        Assert.Equal(("#D1242F", "14"), Svg.StyleOf(before, "Stop()"));
        Assert.Equal("line-through", (string?)Svg.TextElement(before, "Stop()").Attribute("text-decoration"));
    }

    [Fact]
    public void Fills_a_removed_class_red_before()
    {
        var before = Before(Svg.Diagram(Svg.Class("A"), Svg.Class("B")), Svg.Diagram(Svg.Class("A")));

        Assert.Equal("#FFEBE9", Svg.BoxFill(before, "before-elem_B"));
        Assert.Equal(AsDrawn, Svg.StyleOf(Svg.Group(before, "before-elem_B"), "B"));
    }

    [Fact]
    public void Leaves_out_the_before_panel_when_nothing_was_removed_or_changed()
    {
        var picture = SvgComparison.Compare(Svg.Diagram(Svg.Class("A")), Svg.Diagram(Svg.Class("A"), Svg.Class("B"))).Picture;

        Assert.Null(Panel(picture, "before"));
        Assert.NotNull(Panel(picture, "after"));
    }

    [Fact]
    public void Colors_new_relationships_green_and_removed_ones_red()
    {
        var before = Svg.Diagram(Svg.Class("A"), Svg.Class("B"), Svg.Class("C"), Svg.Link("A", "B"));
        var after = Svg.Diagram(Svg.Class("A"), Svg.Class("B"), Svg.Class("C"), Svg.Link("A", "C", "<int>"));

        var picture = SvgComparison.Compare(before, after).Picture;

        var added = Svg.Group(Panel(picture, "after")!, "link_A_C");
        Assert.Equal("#1A7F37", Svg.StyleProperty(added.Element(Svg.Ns + "path")!, "stroke"));
        Assert.Equal("#1A7F37", Svg.StyleProperty(added.Element(Svg.Ns + "polygon")!, "stroke"));
        Assert.Equal(("#1A7F37", "13"), Svg.StyleOf(added, "<int>"));
        var removed = Svg.Group(Panel(picture, "before")!, "before-link_A_B");
        Assert.Equal("#D1242F", Svg.StyleProperty(removed.Element(Svg.Ns + "path")!, "stroke"));
        Assert.Equal("6,4", Svg.StyleProperty(removed.Element(Svg.Ns + "path")!, "stroke-dasharray"));
        Assert.Null(Svg.StyleProperty(added.Element(Svg.Ns + "path")!, "stroke-dasharray"));
    }

    [Fact]
    public void Mutes_labels_of_unchanged_relationships_without_resizing_them()
    {
        var after = After(
            Svg.Diagram(Svg.Class("A"), Svg.Class("B"), Svg.Link("A", "B", "uses")),
            Svg.Diagram(Svg.Class("A"), Svg.Class("B"), Svg.Link("A", "B", "uses"), Svg.Class("C")));

        Assert.Equal(("#383838", "13"), Svg.StyleOf(after, "uses"));
        Assert.Equal("#181818", Svg.StyleProperty(Svg.Group(after, "link_A_B").Element(Svg.Ns + "path")!, "stroke"));
    }

    [Theory]
    [InlineData("data-qualified-name")]
    [InlineData("data-entity")]
    public void Matches_classes_by_name_in_newer_plantuml_output(string nameAttribute)
    {
        string Entity(string id, string name) =>
            $"""<g class="entity" {nameAttribute}="{name}" id="{id}">{Svg.Box}{Svg.Text(name)}</g>""";

        var after = After(Svg.Diagram(Entity("ent0002", "A")), Svg.Diagram(Entity("ent0002", "B"), Entity("ent0003", "A")));

        Assert.Equal("#DAFBE1", Svg.BoxFill(after, "ent0002"));
        Assert.Equal("#F1F1F1", Svg.BoxFill(after, "ent0003"));
        Assert.Equal(Muted, Svg.StyleOf(after, "A"));
    }

    [Fact]
    public void Summarizes_the_changes_in_a_legend()
    {
        var picture = SvgComparison.Compare(
            Svg.Diagram(Svg.Class("A", "Run()"), Svg.Class("B"), Svg.Link("A", "B")),
            Svg.Diagram(Svg.Class("A", "Run(fast:bool)", "Stop()"), Svg.Class("C"))).Picture;

        var legend = Legend(picture);
        Assert.Contains("Classes: 1 added · 1 changed · 1 removed", legend);
        Assert.Contains("Members: 1 added · 1 changed · 0 removed", legend);
        Assert.Contains("Relationships: 0 added · 1 removed", legend);
    }

    [Fact]
    public void Says_so_when_nothing_changed()
    {
        var picture = SvgComparison.Compare(Svg.Diagram(Svg.Class("A")), Svg.Diagram(Svg.Class("A"))).Picture;

        Assert.Contains("No changes", Legend(picture));
    }

    [Fact]
    public void Leaves_the_inputs_unchanged()
    {
        var before = Svg.Diagram(Svg.Class("A", "Run()"), Svg.Class("D"));
        var after = Svg.Diagram(Svg.Class("A", "Run()", "Stop()"), Svg.Class("B"));
        var beforeXml = before.ToString();
        var afterXml = after.ToString();

        SvgComparison.Compare(before, after);
        SvgComparison.Compare(before, after, focus: true);

        Assert.Equal(beforeXml, before.ToString());
        Assert.Equal(afterXml, after.ToString());
    }

    [Fact]
    public void Focus_view_shows_only_the_classes_that_changed()
    {
        var picture = SvgComparison.Compare(
            Svg.Diagram(Svg.Class("Same", "Id : int"), Svg.Class("Changed", "Run()"), Svg.Class("Gone"), Svg.Link("Same", "Gone")),
            Svg.Diagram(Svg.Class("Same", "Id : int"), Svg.Class("Changed", "Run()", "Stop()"), Svg.Class("New"), Svg.Link("Same", "New")),
            focus: true).Picture;

        var tiles = picture.Descendants(Svg.Ns + "g")
            .Where(g => ((string?)g.Attribute("class"))?.StartsWith("tile ") == true)
            .Select(g => (string?)g.Attribute("class"))
            .ToList();
        Assert.Equal(["tile added", "tile changed after", "tile removed"], tiles);
        Assert.DoesNotContain("Same", picture.Descendants(Svg.Ns + "text").Select(text => text.Value));
        var relationships = picture.Descendants(Svg.Ns + "g").Single(g => (string?)g.Attribute("class") == "relationships").Value;
        Assert.Contains("+ Same → New", relationships);
        Assert.Contains("− Same → Gone", relationships);
    }

    [Fact]
    public void Focus_view_shows_a_changed_class_before_and_after_when_members_were_removed()
    {
        var picture = SvgComparison.Compare(
            Svg.Diagram(Svg.Class("Changed", "Run()")),
            Svg.Diagram(Svg.Class("Changed", "Stop()")),
            focus: true).Picture;

        var tiles = picture.Descendants(Svg.Ns + "g")
            .Select(g => (string?)g.Attribute("class"))
            .Where(c => c?.StartsWith("tile ") == true);
        Assert.Equal(["tile changed before", "tile changed after"], tiles);
    }

    [Fact]
    public void Highlights_the_axon_sample()
    {
        var picture = SvgComparison.Compare(Svg.Sample("axon-before.svg"), Svg.Sample("axon-after.svg")).Picture;

        var after = Panel(picture, "after")!;
        var newClasses = after.Descendants(Svg.Ns + "g")
            .Where(g => (string?)g.Element(Svg.Ns + "rect")?.Attribute("fill") == "#DAFBE1")
            .Select(g => (string?)g.Attribute("id"));
        Assert.Equal(["elem_WrappedDuplicateCommandHandlerCallbackResolver", "elem_WrappedCommandHandlerCallback", "elem_Unit"], newClasses);

        var commandBus = Svg.Group(after, "elem_ICommandBus");
        Assert.Equal(Added, Svg.StyleOf(commandBus, "SubscribeAsync(commandName:string, handler:MessageHandler<ICommandMessage<object>>) : Task<IAsyncDisposable>"));
        Assert.Equal(Muted, Svg.StyleOf(commandBus, "DispatchAsync(command:ICommandMessage<object>) : Task"));

        Assert.Equal("#FFEBE9", Svg.BoxFill(Panel(picture, "before")!, "before-elem_QueryResponseMessageExtensions"));
    }

    [Fact]
    public void Focus_view_of_the_axon_sample_is_a_fraction_of_the_full_width()
    {
        var full = SvgComparison.Compare(Svg.Sample("axon-before.svg"), Svg.Sample("axon-after.svg")).Picture;
        var focus = SvgComparison.Compare(Svg.Sample("axon-before.svg"), Svg.Sample("axon-after.svg"), focus: true).Picture;

        Assert.True(Width(focus) < Width(full) / 4, $"focus {Width(focus)} vs full {Width(full)}");
    }

    private static XElement After(XDocument before, XDocument after) => Panel(SvgComparison.Compare(before, after).Picture, "after")!;

    private static XElement Before(XDocument before, XDocument after) => Panel(SvgComparison.Compare(before, after).Picture, "before")!;

    private static XElement? Panel(XDocument picture, string name) =>
        picture.Descendants(Svg.Ns + "g").SingleOrDefault(g => (string?)g.Attribute("class") == $"panel {name}");

    private static string Legend(XDocument picture) =>
        string.Join("\n", picture.Descendants(Svg.Ns + "g").Single(g => (string?)g.Attribute("class") == "legend").Descendants(Svg.Ns + "text").Select(text => text.Value));

    private static double Width(XDocument picture) => double.Parse((string)picture.Root!.Attribute("width")!, System.Globalization.CultureInfo.InvariantCulture);
}
