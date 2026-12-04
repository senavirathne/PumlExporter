using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PumlExporter;

/// <summary>Writes <see cref="DiagramChanges"/> as text: Markdown for people, JSON for other tools.</summary>
public static class ChangeReport
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>One line each for classes, members and relationships, or one line saying nothing changed.</summary>
    public static IReadOnlyList<string> SummaryLines(DiagramChanges changes) =>
        changes.IsEmpty
            ? ["No changes: both versions have the same classes, members and relationships."]
            :
            [
                $"Classes: {changes.ClassCounts.Added} added · {changes.ClassCounts.Changed} changed · {changes.ClassCounts.Removed} removed",
                $"Members: {changes.MemberCounts.Added} added · {changes.MemberCounts.Changed} changed · {changes.MemberCounts.Removed} removed",
                $"Relationships: {changes.RelationshipCounts.Added} added · {changes.RelationshipCounts.Removed} removed",
            ];

    public static string ToMarkdown(DiagramChanges changes, string? beforeName = null, string? afterName = null)
    {
        var markdown = new StringBuilder("# What changed\n\n");
        if (beforeName is not null && afterName is not null)
        {
            markdown.Append($"Comparing {Code(beforeName)} with {Code(afterName)}.\n\n");
        }

        if (changes.IsEmpty)
        {
            return markdown.Append(SummaryLines(changes)[0]).Append('\n').ToString();
        }

        markdown.Append("| | Added | Changed | Removed |\n| --- | ---: | ---: | ---: |\n")
            .Append($"| Classes | {changes.ClassCounts.Added} | {changes.ClassCounts.Changed} | {changes.ClassCounts.Removed} |\n")
            .Append($"| Members | {changes.MemberCounts.Added} | {changes.MemberCounts.Changed} | {changes.MemberCounts.Removed} |\n")
            .Append($"| Relationships | {changes.RelationshipCounts.Added} | – | {changes.RelationshipCounts.Removed} |\n");

        AppendSection(markdown, "Added classes", changes.AddedClasses.Select(name => Code(name)));
        AppendSection(markdown, "Removed classes", changes.RemovedClasses.Select(name => Code(name)));
        if (changes.ChangedClasses.Count > 0)
        {
            markdown.Append("\n## Changed classes\n");
            foreach (var classChanges in changes.ChangedClasses)
            {
                markdown.Append($"\n### {Code(classChanges.Name)}\n\n");
                var lines = classChanges.AddedMembers.Select(member => $"Added {Code(member)}")
                    .Concat(classChanges.ChangedMembers.Select(change => $"Changed {Code(change.Before)} to {Code(change.After)}"))
                    .Concat(classChanges.RemovedMembers.Select(member => $"Removed {Code(member)}"));
                markdown.AppendJoin("", lines.Select(line => $"- {line}\n"));
            }
        }

        AppendSection(markdown, "Relationships",
            changes.AddedRelationships.Select(relationship => $"Added {Describe(relationship)}")
                .Concat(changes.RemovedRelationships.Select(relationship => $"Removed {Describe(relationship)}")));
        return markdown.ToString();
    }

    public static string ToJson(DiagramChanges changes, string? beforeName = null, string? afterName = null)
    {
        var report = new
        {
            before = beforeName,
            after = afterName,
            summary = new
            {
                classes = Counts(changes.ClassCounts),
                members = Counts(changes.MemberCounts),
                relationships = new { added = changes.RelationshipCounts.Added, removed = changes.RelationshipCounts.Removed },
            },
            addedClasses = changes.AddedClasses,
            removedClasses = changes.RemovedClasses,
            changedClasses = changes.ChangedClasses.Select(c => new
            {
                name = c.Name,
                addedMembers = c.AddedMembers,
                changedMembers = c.ChangedMembers.Select(change => new { before = change.Before, after = change.After }),
                removedMembers = c.RemovedMembers,
            }),
            addedRelationships = changes.AddedRelationships.Select(Json),
            removedRelationships = changes.RemovedRelationships.Select(Json),
        };
        return JsonSerializer.Serialize(report, JsonOptions) + "\n";
    }

    private static void AppendSection(StringBuilder markdown, string title, IEnumerable<string> lines)
    {
        var items = lines.ToList();
        if (items.Count > 0)
        {
            markdown.Append($"\n## {title}\n\n").AppendJoin("", items.Select(item => $"- {item}\n"));
        }
    }

    private static string Describe(Relationship relationship) =>
        $"{Code(relationship.From)} → {Code(relationship.To)}" + (relationship.Label is null ? "" : $" {Code(relationship.Label)}");

    // Inline code; text that itself contains a backtick needs a double-backtick fence.
    private static string Code(string text) => text.Contains('`') ? $"`` {text} ``" : $"`{text}`";

    private static object Counts(ChangeCounts counts) => new { added = counts.Added, changed = counts.Changed, removed = counts.Removed };

    private static object Json(Relationship relationship) => new { from = relationship.From, to = relationship.To, label = relationship.Label };
}
