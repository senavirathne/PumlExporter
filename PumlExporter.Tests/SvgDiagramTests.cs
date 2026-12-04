namespace PumlExporter.Tests;

public class SvgDiagramTests
{
    [Fact]
    public void Reads_classes_and_their_member_lines()
    {
        var diagram = SvgDiagram.Read(Svg.Diagram(Svg.Class("Order", "Id : int", "Ship(to:Address) : Task"))).ToDiagram();

        var order = Assert.Single(diagram.Classes);
        Assert.Equal("Order", order.Name);
        Assert.Equal(["Id : int", "Ship(to:Address) : Task"], order.Members);
    }

    [Theory]
    [InlineData("data-qualified-name")]
    [InlineData("data-entity")]
    public void Reads_class_names_from_data_attributes_in_newer_plantuml_output(string nameAttribute)
    {
        var svg = Svg.Diagram($"""<g class="entity" {nameAttribute}="Order" id="ent0002">{Svg.Box}{Svg.Text("Order")}{Svg.Text("Id : int")}</g>""");

        var order = Assert.Single(SvgDiagram.Read(svg).ToDiagram().Classes);

        Assert.Equal("Order", order.Name);
        Assert.Equal(["Id : int"], order.Members);
    }

    [Fact]
    public void Reads_relationships_from_the_comments_before_links()
    {
        var svg = Svg.Diagram(
            Svg.Class("Order"),
            Svg.Class("Payment"),
            Svg.Link("Order", "Payment"),
            Svg.Link("Payment", "Order", "<int>", reverse: false));

        var relationships = SvgDiagram.Read(svg).ToDiagram().Relationships;

        Assert.Equal([new Relationship("Order", "Payment"), new Relationship("Payment", "Order", "<int>")], relationships);
    }

    [Fact]
    public void Reads_relationships_between_entity_ids_in_newer_plantuml_output()
    {
        var svg = Svg.Diagram(
            $"""<g class="entity" data-qualified-name="Order" id="ent0002">{Svg.Box}{Svg.Text("Order")}</g>""",
            $"""<g class="entity" data-qualified-name="Payment" id="ent0003">{Svg.Box}{Svg.Text("Payment")}</g>""",
            """<g class="link" data-entity-1="ent0002" data-entity-2="ent0003" id="lnk4"><path d="M0,0 L1,1"/></g>""");

        var relationship = Assert.Single(SvgDiagram.Read(svg).ToDiagram().Relationships);

        Assert.Equal(new Relationship("Order", "Payment"), relationship);
    }

    [Fact]
    public void Rejects_an_svg_without_plantuml_classes()
    {
        var exception = Assert.Throws<InvalidDataException>(() => SvgDiagram.Read(Svg.Diagram("""<rect fill="#FFFFFF"/>""")));

        Assert.Contains("No PlantUML classes", exception.Message);
    }

    [Fact]
    public void Reads_the_axon_sample()
    {
        var diagram = SvgDiagram.Read(Svg.Sample("axon-after.svg")).ToDiagram();

        Assert.Equal(50, diagram.Classes.Count);
        Assert.Equal(42, diagram.Relationships.Count);
        Assert.Contains(new Relationship("MessageHandler`1", "WrappedCommandHandlerCallback", "<ICommandMessage<object>>"), diagram.Relationships);
        var messageHandler = diagram.Classes.Single(c => c.Name == "MessageHandler`1");
        Assert.Equal("TMessage", messageHandler.Members[0]);
    }
}
