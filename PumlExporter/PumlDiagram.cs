using System.Text.RegularExpressions;

namespace PumlExporter;

/// <summary>
/// The text of a PlantUML class diagram, with the lines that declare classes, members and relationships.
/// Understands the common syntax, such as PlantUmlClassDiagramGenerator writes; other lines are kept as they are.
/// </summary>
public sealed partial class PumlDiagram
{
    private PumlDiagram(IReadOnlyList<string> lines, IReadOnlyList<PumlClass> classes, IReadOnlyList<PumlRelationship> relationships)
    {
        Lines = lines;
        Classes = classes;
        Relationships = relationships;
    }

    public IReadOnlyList<string> Lines { get; }

    public IReadOnlyList<PumlClass> Classes { get; }

    public IReadOnlyList<PumlRelationship> Relationships { get; }

    /// <exception cref="InvalidDataException">The text declares no classes.</exception>
    public static PumlDiagram Parse(string text)
    {
        var lines = text.TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n');
        var declared = lines.Select(line => ClassDeclaration().Match(line)).Where(match => match.Success).Select(NameOf).ToHashSet();
        if (declared.Count == 0)
        {
            throw new InvalidDataException("No classes found in the PlantUML text.");
        }

        var classes = new List<ClassBuilder>();
        var relationships = new List<PumlRelationship>();
        ClassBuilder? openClass = null;
        string? openBlockEnd = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (openClass is not null)
            {
                if (trimmed == "}")
                {
                    openClass.BodyEnd = i;
                    openClass = null;
                }
                else if (IsMember(trimmed))
                {
                    openClass.Members.Add(new PumlMember(trimmed, i, InBody: true));
                }
            }
            else if (openBlockEnd is not null)
            {
                if (trimmed.Replace(" ", "").StartsWith(openBlockEnd, StringComparison.OrdinalIgnoreCase))
                {
                    openBlockEnd = null;
                }
            }
            else if (BlockStart().Match(trimmed) is { Success: true } block)
            {
                openBlockEnd = "end" + block.Groups["keyword"].Value;
            }
            else if (ClassDeclaration().Match(lines[i]) is { Success: true } declaration)
            {
                var declaredClass = new ClassBuilder(NameOf(declaration), i);
                classes.Add(declaredClass);
                if (declaration.Groups["open"].Success && !declaration.Groups["close"].Success)
                {
                    openClass = declaredClass;
                }
            }
            else if (RelationshipLine().Match(lines[i]) is { Success: true } relationship)
            {
                relationships.Add(new PumlRelationship(ToRelationship(relationship), i));
            }
            else if (ColonMember().Match(lines[i]) is { Success: true } colonMember && declared.Contains(Unquote(colonMember.Groups["name"].Value)))
            {
                var name = Unquote(colonMember.Groups["name"].Value);
                var owner = classes.LastOrDefault(c => c.Name == name);
                if (owner is null)
                {
                    classes.Add(owner = new ClassBuilder(name, i));
                }

                owner.Members.Add(new PumlMember(colonMember.Groups["member"].Value.Trim(), i, InBody: false));
            }
        }

        return new PumlDiagram(lines, [.. classes.Select(c => c.Build())], relationships);
    }

    public Diagram ToDiagram() =>
        new([.. Classes.Select(c => new DiagramClass(c.Name, [.. c.Members.Select(member => member.Text)]))],
            [.. Relationships.Select(r => r.Relationship)]);

    /// <summary>Where <paramref name="line"/> declares a class, the position just after its name and generic parameters.</summary>
    internal static int? EndOfName(string line)
    {
        var declaration = ClassDeclaration().Match(line);
        if (!declaration.Success)
        {
            return null;
        }

        var name = declaration.Groups["name"];
        var end = name.Index + name.Length;
        if (end < line.Length && line[end] == '<' && !line[end..].StartsWith("<<"))
        {
            for (var depth = 0; end < line.Length; end++)
            {
                depth += line[end] switch { '<' => 1, '>' => -1, _ => 0 };
                if (depth == 0)
                {
                    return end + 1;
                }
            }
        }

        return name.Index + name.Length;
    }

    /// <summary>Where <paramref name="line"/> is a relationship, the arrow's position and text.</summary>
    internal static Group? Arrow(string line) =>
        RelationshipLine().Match(line) is { Success: true } relationship ? relationship.Groups["arrow"] : null;

    private static bool IsMember(string trimmed) =>
        trimmed.Length > 0
        && !trimmed.StartsWith('\'')
        && !Separator().IsMatch(trimmed);

    private static string NameOf(Match declaration) =>
        declaration.Groups["alias"].Success ? declaration.Groups["alias"].Value : Unquote(declaration.Groups["name"].Value);

    private static string Unquote(string name) => name.Length >= 2 && name[0] == '"' && name[^1] == '"' ? name[1..^1] : name;

    private static Relationship ToRelationship(Match relationship)
    {
        var labels = new[] { "fromLabel", "toLabel", "label" }
            .Select(group => relationship.Groups[group])
            .Where(group => group.Success && group.Value.Trim().Length > 0)
            .Select(group => group.Value.Trim())
            .ToList();
        return new Relationship(
            Unquote(relationship.Groups["from"].Value),
            Unquote(relationship.Groups["to"].Value),
            labels.Count == 0 ? null : string.Join(" ", labels),
            ArrowKind(relationship.Groups["arrow"].Value));
    }

    // The arrow without its colour, direction or length: "-[#red]up->" and "-->" are both "->".
    private static string ArrowKind(string arrow) =>
        Dashes().Replace(Dots().Replace(ArrowDecoration().Replace(arrow, ""), "."), "-");

    private sealed class ClassBuilder(string name, int line)
    {
        public string Name { get; } = name;

        public int? BodyEnd { get; set; }

        public List<PumlMember> Members { get; } = [];

        public PumlClass Build() => new(Name, line, BodyEnd, Members);
    }

    private const string Name = """(?:"[^"]+"|[\w.$`]+)""";

    [GeneratedRegex("""^\s*(?:abstract\s+class|static\s+class|abstract|annotation|class|entity|enum|exception|interface|metaclass|protocol|record|stereotype|struct)\s+(?<name>"[^"]+"|[\w.$`]+)(?<rest>[^{}]*?)(?:\s+as\s+(?<alias>[\w.$`]+))?\s*(?<open>\{)?\s*(?<close>\})?\s*$""")]
    private static partial Regex ClassDeclaration();

    [GeneratedRegex("""^\s*(?<from>""" + Name + """)\s+(?:"(?<fromLabel>[^"]*)"\s+)?(?<arrow>(?:<\||<|\*|o|\+|#|x|\}|\^)?[-.]+(?:\[[^\]]*\])?(?:(?:up|down|left|right|u|d|l|r)[-.]+)?[-.]*(?:\|>|>|\*|o|\+|#|x|\{|\^)?)\s+(?:"(?<toLabel>[^"]*)"\s+)?(?<to>""" + Name + """)\s*(?::(?<label>.*))?$""")]
    private static partial Regex RelationshipLine();

    [GeneratedRegex("""^\s*(?<name>""" + Name + """)\s*:\s*(?<member>.+)$""")]
    private static partial Regex ColonMember();

    // Blocks whose lines are text, not diagram: a note without ":" or quotes, a legend, a multi-line title, header or footer.
    [GeneratedRegex(@"^(?:(?<keyword>note)\b(?![^:]*:)(?!.*"")|(?<keyword>legend)(?:\s+(?:top|bottom|left|right|center))*\s*$|(?<keyword>title|header|footer)\s*$)", RegexOptions.IgnoreCase)]
    private static partial Regex BlockStart();

    [GeneratedRegex(@"^(?:--|\.\.|==|__)")]
    private static partial Regex Separator();

    [GeneratedRegex(@"\[[^\]]*\]|(?<=[-.])(?:up|down|left|right|u|d|l|r)(?=[-.])")]
    private static partial Regex ArrowDecoration();

    [GeneratedRegex(@"-+")]
    private static partial Regex Dashes();

    [GeneratedRegex(@"\.+")]
    private static partial Regex Dots();
}

/// <summary>
/// A class and its members. <see cref="Line"/> is where it is declared (or first given a member with "Name : member"),
/// <see cref="BodyEnd"/> the line of the closing brace if it has a body; both are 0-based.
/// </summary>
public sealed record PumlClass(string Name, int Line, int? BodyEnd, IReadOnlyList<PumlMember> Members);

/// <summary>A member line: inside its class's braces, or written as "Class : member".</summary>
public sealed record PumlMember(string Text, int Line, bool InBody);

public sealed record PumlRelationship(Relationship Relationship, int Line);
