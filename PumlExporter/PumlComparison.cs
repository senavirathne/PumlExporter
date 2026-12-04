using System.Text.RegularExpressions;

namespace PumlExporter;

/// <summary>
/// Compares two versions of a PlantUML class diagram's text and writes one merged diagram that PlantUML can draw:
/// the newer version with additions in green and changes in amber, plus what was removed, struck through in red.
/// </summary>
public static partial class PumlComparison
{
    private const string AddedStereotype = "<<added>>";
    private const string RemovedStereotype = "<<removed>>";

    private static readonly string[] Styles =
    [
        "' Changes drawn by PumlExporter: added in green, changed in amber, removed in red.",
        $"skinparam classFontColor {Palette.Muted}",
        $"skinparam classAttributeFontColor {Palette.Muted}",
        $"skinparam classStereotypeFontColor {Palette.Muted}",
        $"skinparam arrowFontColor {Palette.Muted}",
        $"skinparam classBackgroundColor{AddedStereotype} {Palette.AddedFill}",
        $"skinparam classBorderColor{AddedStereotype} {Palette.Added}",
        $"skinparam classFontColor{AddedStereotype} #000000",
        $"skinparam classAttributeFontColor{AddedStereotype} #000000",
        $"skinparam classStereotypeFontColor{AddedStereotype} {Palette.Added}",
        $"skinparam classBackgroundColor{RemovedStereotype} {Palette.RemovedFill}",
        $"skinparam classBorderColor{RemovedStereotype} {Palette.Removed}",
        $"skinparam classFontColor{RemovedStereotype} #000000",
        $"skinparam classAttributeFontColor{RemovedStereotype} #000000",
        $"skinparam classStereotypeFontColor{RemovedStereotype} {Palette.Removed}",
    ];

    /// <exception cref="InvalidDataException">A text declares no classes.</exception>
    public static (DiagramChanges Changes, string Picture) Compare(string before, string after) =>
        Compare(PumlDiagram.Parse(before), PumlDiagram.Parse(after));

    public static (DiagramChanges Changes, string Picture) Compare(PumlDiagram before, PumlDiagram after)
    {
        var changes = DiagramChanges.Between(before.ToDiagram(), after.ToDiagram());
        var edit = new Edit(after.Lines);

        var start = IndexOf(after.Lines, "@startuml") ?? -1;
        edit.InsertBefore(start + 1, Styles);

        var added = changes.AddedClasses.ToHashSet();
        foreach (var addedClass in after.Classes.Where(c => added.Contains(c.Name)))
        {
            edit.Replace(addedClass.Line, WithStereotype(after.Lines[addedClass.Line], AddedStereotype));
        }

        foreach (var classChanges in changes.ChangedClasses)
        {
            MarkMembers(edit, after, classChanges);
        }

        var relationships = after.Relationships.Select(r => r.Relationship).ToList();
        foreach (var index in DiagramChanges.Unmatched(relationships, [.. before.Relationships.Select(r => r.Relationship)]))
        {
            var line = after.Relationships[index].Line;
            edit.Replace(line, WithArrowStyle(after.Lines[line], $"{Palette.Added},bold"));
        }

        var end = IndexOf(after.Lines, "@enduml") ?? after.Lines.Count;
        var removed = changes.RemovedClasses.ToHashSet();
        var removedClassLines = before.Classes
            .Where(c => removed.Contains(c.Name))
            .SelectMany(c => ClassLines(before, c))
            .ToList();
        var beforeRelationships = before.Relationships.Select(r => r.Relationship).ToList();
        var removedRelationshipLines = DiagramChanges.Unmatched(beforeRelationships, relationships)
            .Select(index => WithArrowStyle(before.Lines[before.Relationships[index].Line], $"{Palette.Removed},dashed"))
            .ToList();
        edit.InsertBefore(end, removedClassLines.Count == 0 ? [] : ["' Removed classes", .. removedClassLines]);
        edit.InsertBefore(end, removedRelationshipLines.Count == 0 ? [] : ["' Removed relationships", .. removedRelationshipLines]);
        edit.InsertBefore(end, Legend(changes));

        return (changes, string.Join("\n", edit.Result()));
    }

    private static void MarkMembers(Edit edit, PumlDiagram after, ClassChanges classChanges)
    {
        var afterClasses = after.Classes.Where(c => c.Name == classChanges.Name).ToList();
        var addedMembers = classChanges.AddedMembers.ToHashSet();
        var changedMembers = classChanges.ChangedMembers.ToDictionary(change => change.After, change => change.Before);

        foreach (var member in afterClasses.SelectMany(c => c.Members))
        {
            var line = after.Lines[member.Line];
            if (addedMembers.Contains(member.Text))
            {
                edit.Replace(member.Line, Colored(line, member.InBody, Palette.Added));
            }
            else if (changedMembers.TryGetValue(member.Text, out var oldText))
            {
                var oldLine = member.InBody ? Indentation(line) + oldText : $"{classChanges.Name} : {oldText}";
                edit.InsertBefore(member.Line, [Colored(oldLine, member.InBody, Palette.Removed, strikeThrough: true)]);
                edit.Replace(member.Line, Colored(line, member.InBody, Palette.Changed));
            }
        }

        // Removed members go back in at the end of the class body, or after the class's last member line.
        var home = afterClasses.FirstOrDefault(c => c.BodyEnd is not null) ?? afterClasses[0];
        if (home.BodyEnd is { } bodyEnd)
        {
            var indentation = home.Members.Count > 0 ? Indentation(after.Lines[home.Members[^1].Line]) : "    ";
            edit.InsertBefore(bodyEnd, classChanges.RemovedMembers.Select(member =>
                Colored(indentation + member, inBody: true, Palette.Removed, strikeThrough: true)));
        }
        else
        {
            var lastLine = home.Members.Count > 0 ? home.Members[^1].Line : home.Line;
            edit.InsertBefore(lastLine + 1, classChanges.RemovedMembers.Select(member =>
                Colored($"{classChanges.Name} : {member}", inBody: false, Palette.Removed, strikeThrough: true)));
        }
    }

    // Colours a member's text, after its visibility sign and modifiers so PlantUML still draws its icon.
    private static string Colored(string line, bool inBody, string color, bool strikeThrough = false)
    {
        var owner = "";
        if (!inBody && ColonMemberLine().Match(line) is { Success: true } colonMember)
        {
            owner = colonMember.Groups["owner"].Value;
            line = colonMember.Groups["member"].Value;
        }

        // Inside a colour tag, write stereotypes as PlantUML shows them, so "<<get>>" can't be read as a tag.
        var member = MemberParts().Match(line);
        var text = Stereotype().Replace(member.Groups["text"].Value, "«$1»");
        return $"{owner}{member.Groups["lead"].Value}<color:{color}>{(strikeThrough ? $"<s>{text}</s>" : text)}</color>";
    }

    private static string WithStereotype(string declaration, string stereotype) =>
        PumlDiagram.EndOfName(declaration) is { } position
            ? declaration.Insert(position, " " + stereotype)
            : declaration;

    // "A --> B" becomes "A -[#1A7F37,bold]-> B"; an arrow that already has a style keeps it after ours.
    private static string WithArrowStyle(string line, string style)
    {
        if (PumlDiagram.Arrow(line) is not { } arrow)
        {
            return line;
        }

        var bracket = arrow.Value.IndexOf('[');
        var styled = bracket >= 0
            ? arrow.Value.Insert(bracket + 1, style + ",")
            : arrow.Value.Insert(arrow.Value.IndexOfAny(['-', '.']) + 1, $"[{style}]");
        return line[..arrow.Index] + styled + line[(arrow.Index + arrow.Length)..];
    }

    private static IEnumerable<string> ClassLines(PumlDiagram diagram, PumlClass removedClass)
    {
        yield return WithStereotype(diagram.Lines[removedClass.Line], RemovedStereotype);
        if (removedClass.BodyEnd is { } bodyEnd)
        {
            for (var line = removedClass.Line + 1; line <= bodyEnd; line++)
            {
                yield return diagram.Lines[line];
            }
        }
        else
        {
            foreach (var member in removedClass.Members.Where(member => member.Line != removedClass.Line))
            {
                yield return diagram.Lines[member.Line];
            }
        }
    }

    private static string[] Legend(DiagramChanges changes) =>
    [
        "legend top left",
        "<b>What changed</b>",
        $"<back:{Palette.AddedFill}><color:{Palette.Added}> Added </color></back> <back:{Palette.ChangedFill}><color:{Palette.Changed}> Changed </color></back> <back:{Palette.RemovedFill}><color:{Palette.Removed}> <s>Removed</s> </color></back> <color:{Palette.Muted}> Unchanged </color>",
        .. ChangeReport.SummaryLines(changes).Select(line => line.Replace(" · ", ", ")),
        "endlegend",
    ];

    private static int? IndexOf(IReadOnlyList<string> lines, string keyword)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].TrimStart().StartsWith(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return null;
    }

    private static string Indentation(string line) => line[..(line.Length - line.TrimStart().Length)];

    [GeneratedRegex(@"^(?<lead>\s*(?:[-+#~]\s*)?(?:\{(?:static|abstract|classifier|field|method)\}\s*)*)(?<text>.*?)\s*$")]
    private static partial Regex MemberParts();

    [GeneratedRegex(@"<<(.+?)>>")]
    private static partial Regex Stereotype();

    [GeneratedRegex(@"^(?<owner>\s*(?:""[^""]+""|[\w.$`]+)\s*:\s*)(?<member>.+)$")]
    private static partial Regex ColonMemberLine();

    /// <summary>Replacements and insertions by line number of the original text, applied all at once.</summary>
    private sealed class Edit(IReadOnlyList<string> lines)
    {
        private readonly Dictionary<int, string> _replacements = [];
        private readonly Dictionary<int, List<string>> _insertions = [];

        public void Replace(int line, string text) => _replacements[line] = text;

        public void InsertBefore(int line, IEnumerable<string> texts)
        {
            if (!_insertions.TryGetValue(line, out var list))
            {
                _insertions[line] = list = [];
            }

            list.AddRange(texts);
        }

        public IEnumerable<string> Result()
        {
            for (var i = 0; i <= lines.Count; i++)
            {
                foreach (var inserted in _insertions.GetValueOrDefault(i) ?? [])
                {
                    yield return inserted;
                }

                if (i < lines.Count)
                {
                    yield return _replacements.GetValueOrDefault(i) ?? lines[i];
                }
            }
        }
    }
}
