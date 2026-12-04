namespace PumlExporter.Tests;

public class PumlComparisonTests
{
    private const string Before = """
        @startuml
        class Order {
            + Id : int
            + Total : int
            + Cancel() : void
        }
        class "Repository`1"<T> {
            + Find(id:int) : T
        }
        class Invoice {
            + Number : string
        }
        interface IShippable {
        }
        IShippable <|-- Order
        Order --> "invoice" Invoice
        "Repository`1" "<Order>" <|-- OrderRepository
        @enduml
        """;

    private const string After = """
        @startuml
        class Order {
            + Id : int
            + Total : decimal
            + Ship(to:Address) : Task
        }
        class "Repository`1"<T> {
            + Find(id:int) : T
        }
        class Payment <<record>> {
            + Amount : decimal
        }
        interface IShippable {
        }
        IShippable <|-- Order
        Order --> "payment" Payment
        "Repository`1" "<Order>" <|-- OrderRepository
        @enduml
        """;

    [Fact]
    public void Reads_classes_members_and_relationships()
    {
        var diagram = PumlDiagram.Parse(Before).ToDiagram();

        Assert.Equal(["Order", "Repository`1", "Invoice", "IShippable"], diagram.Classes.Select(c => c.Name));
        Assert.Equal(["+ Id : int", "+ Total : int", "+ Cancel() : void"], diagram.Classes[0].Members);
        Assert.Equal(
            [
                new Relationship("IShippable", "Order", null, "<|-"),
                new Relationship("Order", "Invoice", "invoice", "->"),
                new Relationship("Repository`1", "OrderRepository", "<Order>", "<|-"),
            ],
            diagram.Relationships);
    }

    [Fact]
    public void Reads_members_written_as_class_colon_member()
    {
        var diagram = PumlDiagram.Parse("@startuml\nclass Order\nOrder : + Id : int\nOrder : Ship()\n@enduml").ToDiagram();

        Assert.Equal(["+ Id : int", "Ship()"], Assert.Single(diagram.Classes).Members);
    }

    [Fact]
    public void Finds_the_changes()
    {
        var changes = PumlComparison.Compare(Before, After).Changes;

        Assert.Equal(["Payment"], changes.AddedClasses);
        Assert.Equal(["Invoice"], changes.RemovedClasses);
        var order = Assert.Single(changes.ChangedClasses);
        Assert.Equal(["+ Ship(to:Address) : Task"], order.AddedMembers);
        Assert.Equal([new MemberChange("+ Total : int", "+ Total : decimal")], order.ChangedMembers);
        Assert.Equal(["+ Cancel() : void"], order.RemovedMembers);
        Assert.Equal([new Relationship("Order", "Payment", "payment", "->")], changes.AddedRelationships);
        Assert.Equal([new Relationship("Order", "Invoice", "invoice", "->")], changes.RemovedRelationships);
    }

    [Fact]
    public void Marks_new_classes_and_styles_them()
    {
        var merged = Lines(PumlComparison.Compare(Before, After).Picture);

        Assert.Contains("class Payment <<added>> <<record>> {", merged);
        Assert.Contains("skinparam classBackgroundColor<<added>> #DAFBE1", merged);
    }

    [Fact]
    public void Colors_new_and_changed_members_and_strikes_out_old_ones()
    {
        var merged = Lines(PumlComparison.Compare(Before, After).Picture);

        var order = merged.SkipWhile(line => line != "class Order {").TakeWhile(line => line != "}").ToList();
        Assert.Equal(
            [
                "class Order {",
                "    + Id : int",
                "    + <color:#D1242F><s>Total : int</s></color>",
                "    + <color:#9A6700>Total : decimal</color>",
                "    + <color:#1A7F37>Ship(to:Address) : Task</color>",
                "    + <color:#D1242F><s>Cancel() : void</s></color>",
            ],
            order);
    }

    [Fact]
    public void Adds_removed_classes_and_relationships_back_in_red()
    {
        var merged = Lines(PumlComparison.Compare(Before, After).Picture);

        var end = merged.IndexOf("@enduml");
        var removedClass = merged.IndexOf("class Invoice <<removed>> {");
        Assert.InRange(removedClass, 0, end);
        Assert.Equal("    + Number : string", merged[removedClass + 1]);
        Assert.Contains("Order -[#D1242F,dashed]-> \"invoice\" Invoice", merged);
    }

    [Fact]
    public void Colors_new_relationships_and_leaves_unchanged_lines_alone()
    {
        var merged = Lines(PumlComparison.Compare(Before, After).Picture);

        Assert.Contains("Order -[#1A7F37,bold]-> \"payment\" Payment", merged);
        Assert.Contains("IShippable <|-- Order", merged);
        Assert.Contains("\"Repository`1\" \"<Order>\" <|-- OrderRepository", merged);
        Assert.Contains("class \"Repository`1\"<T> {", merged);
    }

    [Fact]
    public void Treats_a_relationship_with_a_different_arrow_as_a_new_one()
    {
        var changes = PumlComparison.Compare(
            "@startuml\nclass A\nclass B\nA --> B\n@enduml",
            "@startuml\nclass A\nclass B\nA <|-- B\n@enduml").Changes;

        Assert.Equal([new Relationship("A", "B", null, "<|-")], changes.AddedRelationships);
        Assert.Equal([new Relationship("A", "B", null, "->")], changes.RemovedRelationships);
    }

    [Fact]
    public void Adds_a_legend_with_the_counts()
    {
        var merged = PumlComparison.Compare(Before, After).Picture;

        Assert.Contains("legend top left", merged);
        Assert.Contains("Classes: 1 added, 1 changed, 1 removed", merged);
        Assert.Contains("endlegend\n@enduml", merged);
    }

    [Fact]
    public void Rejects_text_without_classes()
    {
        Assert.Throws<InvalidDataException>(() => PumlDiagram.Parse("@startuml\nAlice -> Bob : hello\n@enduml"));
    }

    private static List<string> Lines(string text) => [.. text.Split('\n')];
}
