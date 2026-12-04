using System.Text.Json;

namespace PumlExporter.Tests;

public class ChangeReportTests
{
    private static readonly DiagramChanges Changes = new(
        AddedClasses: ["Payment"],
        RemovedClasses: ["Invoice"],
        ChangedClasses: [new ClassChanges("Order", AddedMembers: ["Ship()"], RemovedMembers: ["Cancel()"], ChangedMembers: [new MemberChange("Total : int", "Total : decimal")])],
        AddedRelationships: [new Relationship("Order", "Payment")],
        RemovedRelationships: [new Relationship("Order", "Invoice", "<int>")]);

    [Fact]
    public void Markdown_report_lists_every_change()
    {
        var markdown = ChangeReport.ToMarkdown(Changes, "old.svg", "new.svg");

        Assert.Contains("Comparing `old.svg` with `new.svg`.", markdown);
        Assert.Contains("| Classes | 1 | 1 | 1 |", markdown);
        Assert.Contains("| Members | 1 | 1 | 1 |", markdown);
        Assert.Contains("| Relationships | 1 | – | 1 |", markdown);
        Assert.Contains("## Added classes\n\n- `Payment`\n", markdown);
        Assert.Contains("## Removed classes\n\n- `Invoice`\n", markdown);
        Assert.Contains("### `Order`\n\n- Added `Ship()`\n- Changed `Total : int` to `Total : decimal`\n- Removed `Cancel()`\n", markdown);
        Assert.Contains("- Added `Order` → `Payment`\n- Removed `Order` → `Invoice` `<int>`\n", markdown);
    }

    [Fact]
    public void Markdown_report_keeps_backticks_in_names_readable()
    {
        var changes = new DiagramChanges(["MessageHandler`1"], [], [], [], []);

        Assert.Contains("- `` MessageHandler`1 ``", ChangeReport.ToMarkdown(changes));
    }

    [Fact]
    public void Markdown_report_says_so_when_nothing_changed()
    {
        var markdown = ChangeReport.ToMarkdown(new DiagramChanges([], [], [], [], []));

        Assert.Contains("No changes", markdown);
        Assert.DoesNotContain("##", markdown);
    }

    [Fact]
    public void Json_report_holds_the_same_changes()
    {
        using var json = JsonDocument.Parse(ChangeReport.ToJson(Changes, "old.svg", "new.svg"));
        var root = json.RootElement;

        Assert.Equal("old.svg", root.GetProperty("before").GetString());
        Assert.Equal(1, root.GetProperty("summary").GetProperty("members").GetProperty("changed").GetInt32());
        Assert.Equal("Payment", root.GetProperty("addedClasses")[0].GetString());
        var order = root.GetProperty("changedClasses")[0];
        Assert.Equal("Order", order.GetProperty("name").GetString());
        Assert.Equal("Total : decimal", order.GetProperty("changedMembers")[0].GetProperty("after").GetString());
        Assert.Equal("<int>", root.GetProperty("removedRelationships")[0].GetProperty("label").GetString());
        Assert.False(root.GetProperty("addedRelationships")[0].TryGetProperty("label", out _));
    }
}
