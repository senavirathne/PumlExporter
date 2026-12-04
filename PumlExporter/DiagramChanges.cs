using System.Text.RegularExpressions;

namespace PumlExporter;

/// <summary>What changed between two versions of a class diagram.</summary>
public sealed record DiagramChanges(
    IReadOnlyList<string> AddedClasses,
    IReadOnlyList<string> RemovedClasses,
    IReadOnlyList<ClassChanges> ChangedClasses,
    IReadOnlyList<Relationship> AddedRelationships,
    IReadOnlyList<Relationship> RemovedRelationships)
{
    public bool IsEmpty => ClassCounts.Total + RelationshipCounts.Total == 0;

    public ChangeCounts ClassCounts => new(AddedClasses.Count, ChangedClasses.Count, RemovedClasses.Count);

    /// <summary>Member changes inside classes that exist in both versions.</summary>
    public ChangeCounts MemberCounts => new(
        ChangedClasses.Sum(c => c.AddedMembers.Count),
        ChangedClasses.Sum(c => c.ChangedMembers.Count),
        ChangedClasses.Sum(c => c.RemovedMembers.Count));

    public ChangeCounts RelationshipCounts => new(AddedRelationships.Count, 0, RemovedRelationships.Count);

    public ClassChanges? For(string className) => ChangedClasses.FirstOrDefault(c => c.Name == className);

    public static DiagramChanges Between(Diagram before, Diagram after)
    {
        var membersBefore = MembersByClass(before);
        var membersAfter = MembersByClass(after);

        return new DiagramChanges(
            [.. membersAfter.Keys.Where(name => !membersBefore.ContainsKey(name))],
            [.. membersBefore.Keys.Where(name => !membersAfter.ContainsKey(name))],
            [
                .. membersAfter.Keys
                    .Where(membersBefore.ContainsKey)
                    .Select(name => ClassChanges.Between(name, membersBefore[name], membersAfter[name]))
                    .Where(changes => !changes.IsEmpty),
            ],
            [.. Unmatched(after.Relationships, before.Relationships).Select(i => after.Relationships[i])],
            [.. Unmatched(before.Relationships, after.Relationships).Select(i => before.Relationships[i])]);
    }

    /// <summary>
    /// Indexes of the items that have no counterpart in <paramref name="other"/>, counting repeats:
    /// two equal items against one leaves the second unmatched.
    /// </summary>
    public static IEnumerable<int> Unmatched<T>(IReadOnlyList<T> items, IReadOnlyList<T> other) where T : notnull
    {
        var available = other.CountBy(item => item).ToDictionary();
        for (var i = 0; i < items.Count; i++)
        {
            if (available.TryGetValue(items[i], out var count) && count > 0)
            {
                available[items[i]] = count - 1;
            }
            else
            {
                yield return i;
            }
        }
    }

    // A class can be drawn more than once, for example in two packages; its members are merged.
    private static OrderedDictionary<string, List<string>> MembersByClass(Diagram diagram)
    {
        var membersByClass = new OrderedDictionary<string, List<string>>();
        foreach (var diagramClass in diagram.Classes)
        {
            if (!membersByClass.TryGetValue(diagramClass.Name, out var members))
            {
                membersByClass.Add(diagramClass.Name, members = []);
            }

            foreach (var member in diagramClass.Members)
            {
                if (!members.Contains(member))
                {
                    members.Add(member);
                }
            }
        }

        return membersByClass;
    }
}

/// <summary>Member changes of a class that exists in both versions.</summary>
public sealed partial record ClassChanges(
    string Name,
    IReadOnlyList<string> AddedMembers,
    IReadOnlyList<string> RemovedMembers,
    IReadOnlyList<MemberChange> ChangedMembers)
{
    public bool IsEmpty => AddedMembers.Count + RemovedMembers.Count + ChangedMembers.Count == 0;

    internal static ClassChanges Between(string name, IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        var removed = before.Except(after).ToList();
        var added = after.Except(before).ToList();

        // A member that was removed and added under the same name, with no other candidate, was changed.
        var changed = new List<MemberChange>();
        foreach (var memberName in removed.Select(MemberName).Distinct().ToList())
        {
            var removedWithName = removed.Where(member => MemberName(member) == memberName).ToList();
            var addedWithName = added.Where(member => MemberName(member) == memberName).ToList();
            if (removedWithName.Count == 1 && addedWithName.Count == 1)
            {
                changed.Add(new MemberChange(removedWithName[0], addedWithName[0]));
                removed.Remove(removedWithName[0]);
                added.Remove(addedWithName[0]);
            }
        }

        return new ClassChanges(name, added, removed, changed);
    }

    // The identifier after any visibility sign, «stereotype» or {modifier}: "«override» Ship(to:Address) : Task" → "Ship".
    private static string MemberName(string member) => MemberNamePattern().Match(member).Groups["name"].Value;

    [GeneratedRegex(@"^(?:\s*(?:«[^»]*»|<<[^>]*>>|\{[^}]*\}|[-+#~]))*\s*(?<name>[^\s(:]*)")]
    private static partial Regex MemberNamePattern();
}

/// <summary>A member whose line changed while its name stayed the same.</summary>
public sealed record MemberChange(string Before, string After);

public sealed record ChangeCounts(int Added, int Changed, int Removed)
{
    public int Total => Added + Changed + Removed;
}
