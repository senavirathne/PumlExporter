namespace PumlExporter.Tests;

public class DiagramChangesTests
{
    [Fact]
    public void Finds_added_and_removed_classes()
    {
        var changes = DiagramChanges.Between(
            Diagram(Class("Order"), Class("Invoice")),
            Diagram(Class("Order"), Class("Payment")));

        Assert.Equal(["Payment"], changes.AddedClasses);
        Assert.Equal(["Invoice"], changes.RemovedClasses);
        Assert.Empty(changes.ChangedClasses);
    }

    [Fact]
    public void Finds_added_and_removed_members_of_a_class()
    {
        var changes = DiagramChanges.Between(
            Diagram(Class("Order", "Id : int", "Cancel()")),
            Diagram(Class("Order", "Id : int", "Ship()")));

        var order = Assert.Single(changes.ChangedClasses);
        Assert.Equal("Order", order.Name);
        Assert.Equal(["Ship()"], order.AddedMembers);
        Assert.Equal(["Cancel()"], order.RemovedMembers);
        Assert.Empty(order.ChangedMembers);
    }

    [Fact]
    public void Pairs_a_removed_and_an_added_member_with_the_same_name_as_a_change()
    {
        var changes = DiagramChanges.Between(
            Diagram(Class("Order", "«readonly» Total : int", "Ship(to:string) : void")),
            Diagram(Class("Order", "«readonly» Total : decimal", "Ship(to:Address) : Task")));

        var order = Assert.Single(changes.ChangedClasses);
        Assert.Equal(
            [new MemberChange("«readonly» Total : int", "«readonly» Total : decimal"), new MemberChange("Ship(to:string) : void", "Ship(to:Address) : Task")],
            order.ChangedMembers);
        Assert.Empty(order.AddedMembers);
        Assert.Empty(order.RemovedMembers);
    }

    [Fact]
    public void Does_not_pair_overloads_it_cannot_tell_apart()
    {
        var changes = DiagramChanges.Between(
            Diagram(Class("Order", "Ship(to:string)")),
            Diagram(Class("Order", "Ship(to:Address)", "Ship(to:Address, by:Date)")));

        var order = Assert.Single(changes.ChangedClasses);
        Assert.Empty(order.ChangedMembers);
        Assert.Equal(["Ship(to:Address)", "Ship(to:Address, by:Date)"], order.AddedMembers);
        Assert.Equal(["Ship(to:string)"], order.RemovedMembers);
    }

    [Fact]
    public void Ignores_unchanged_classes()
    {
        var changes = DiagramChanges.Between(Diagram(Class("Order", "Id : int")), Diagram(Class("Order", "Id : int")));

        Assert.True(changes.IsEmpty);
    }

    [Fact]
    public void Counts_repeated_relationships()
    {
        var uses = new Relationship("Order", "Payment");
        var changes = DiagramChanges.Between(
            Diagram([Class("Order"), Class("Payment"), Class("Invoice")], [uses, new Relationship("Order", "Invoice")]),
            Diagram([Class("Order"), Class("Payment"), Class("Invoice")], [uses, uses]));

        Assert.Equal([uses], changes.AddedRelationships);
        Assert.Equal([new Relationship("Order", "Invoice")], changes.RemovedRelationships);
    }

    [Fact]
    public void Treats_a_relationship_with_a_new_label_as_a_different_one()
    {
        var changes = DiagramChanges.Between(
            Diagram([Class("A"), Class("B")], [new Relationship("A", "B", "<int>")]),
            Diagram([Class("A"), Class("B")], [new Relationship("A", "B", "<long>")]));

        Assert.Equal([new Relationship("A", "B", "<long>")], changes.AddedRelationships);
        Assert.Equal([new Relationship("A", "B", "<int>")], changes.RemovedRelationships);
    }

    [Fact]
    public void Counts_member_changes_only_inside_classes_that_exist_on_both_sides()
    {
        var changes = DiagramChanges.Between(
            Diagram(Class("Order", "Id : int"), Class("Invoice", "Total : int")),
            Diagram(Class("Order", "Id : int", "Ship()"), Class("Payment", "Amount : int")));

        Assert.Equal(new ChangeCounts(Added: 1, Changed: 1, Removed: 1), changes.ClassCounts);
        Assert.Equal(new ChangeCounts(Added: 1, Changed: 0, Removed: 0), changes.MemberCounts);
        Assert.Equal(new ChangeCounts(Added: 0, Changed: 0, Removed: 0), changes.RelationshipCounts);
    }

    private static Diagram Diagram(params DiagramClass[] classes) => new(classes, []);

    private static Diagram Diagram(DiagramClass[] classes, Relationship[] relationships) => new(classes, relationships);

    private static DiagramClass Class(string name, params string[] members) => new(name, members);
}
