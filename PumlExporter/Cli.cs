using System.Text;
using System.Text.RegularExpressions;

namespace PumlExporter;

/// <summary>The command line: arguments in, files and messages out.</summary>
public static partial class Cli
{
    public const string Usage = """
        Usage:
          pumlexporter                          Asks for the two files, step by step.
          pumlexporter <old> <new> [<output>]   Compares two versions of a diagram.
          pumlexporter <file> [<output>] --git <old-commit>[..<new-commit>]
                                                Compares a diagram file between two git commits,
                                                or with the file as it is now.

        <old>, <new> and <file> are PlantUML class diagrams: .svg pictures or .puml text.
        The picture of the changes is saved next to the new file as <name>.changes.svg
        (or <name>.changes.puml) unless you give an <output>.

        Options:
          --focus           Draw only the classes that changed (.svg only).
          --report <file>   Also save a list of the changes: .md to read, .json for other tools.
          -h, --help        Show this help.
        """;

    private static readonly Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    public static int Run(string[] args, TextReader input, TextWriter output, TextWriter error)
    {
        if (args.Length == 0)
        {
            return Guided(input, output, error);
        }

        if (args.Any(arg => arg is "-h" or "--help"))
        {
            output.WriteLine(Usage);
            return 0;
        }

        if (!Options.TryParse(args, out var options, out var problem))
        {
            error.WriteLine(problem);
            error.WriteLine();
            error.WriteLine(Usage);
            return 2;
        }

        return Compare(options, output, error);
    }

    private static int Compare(Options options, TextWriter output, TextWriter error)
    {
        try
        {
            var (before, after, newFile) = Read(options);
            var result = Comparison.Run(before, after, options.Focus);

            var picture = options.Output ?? NextTo(newFile, ".changes" + result.Extension);
            File.WriteAllText(picture, result.Picture, Utf8);
            if (options.Report is { } report)
            {
                var text = Path.GetExtension(report).Equals(".json", StringComparison.OrdinalIgnoreCase)
                    ? ChangeReport.ToJson(result.Changes, before.Name, after.Name)
                    : ChangeReport.ToMarkdown(result.Changes, before.Name, after.Name);
                File.WriteAllText(report, text, Utf8);
            }

            foreach (var line in ChangeReport.SummaryLines(result.Changes))
            {
                output.WriteLine(line);
            }

            output.WriteLine($"Picture: {Path.GetFullPath(picture)}");
            if (options.Report is not null)
            {
                output.WriteLine($"Report:  {Path.GetFullPath(options.Report)}");
            }

            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            error.WriteLine($"pumlexporter: {e.Message}");
            return 1;
        }
    }

    private static (DiagramFile Before, DiagramFile After, string NewFile) Read(Options options)
    {
        if (options.GitFrom is { } from)
        {
            var file = options.Files[0];
            var before = new DiagramFile($"{file} at {from}", Git.Show(from, file));
            var after = options.GitTo is { } to
                ? new DiagramFile($"{file} at {to}", Git.Show(to, file))
                : new DiagramFile(file, File.ReadAllText(file));
            return (before, after, file);
        }

        return (Load(options.Files[0]), Load(options.Files[1]), options.Files[1]);
    }

    private static DiagramFile Load(string path) => new(path, File.ReadAllText(path));

    private static string NextTo(string file, string suffix) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file))!, Path.GetFileNameWithoutExtension(file) + suffix);

    // For people who double-click the app instead of typing a command.
    private static int Guided(TextReader input, TextWriter output, TextWriter error)
    {
        output.WriteLine("PumlExporter shows what changed between two versions of a PlantUML class diagram.");
        output.WriteLine();
        var oldFile = AskForFile(input, output, "Step 1 of 2: drag the OLD diagram file into this window, then press Enter.");
        var newFile = oldFile is null ? null : AskForFile(input, output, "Step 2 of 2: drag the NEW diagram file into this window, then press Enter.");
        if (oldFile is null || newFile is null)
        {
            error.WriteLine(Usage);
            return 2;
        }

        output.WriteLine();
        var exitCode = Compare(new Options([oldFile, newFile], Output: null, Report: NextTo(newFile, ".changes.md")), output, error);
        if (exitCode == 0)
        {
            output.WriteLine("Open the picture in your web browser to see the changes.");
        }

        output.WriteLine();
        output.WriteLine("Press Enter to close.");
        input.ReadLine();
        return exitCode;
    }

    private static string? AskForFile(TextReader input, TextWriter output, string prompt)
    {
        output.WriteLine(prompt);
        while (true)
        {
            output.Write("> ");
            if (input.ReadLine() is not { } line)
            {
                return null;
            }

            var path = DraggedPath(line);
            if (File.Exists(path))
            {
                return path;
            }

            output.WriteLine(path.Length == 0
                ? "Drag a file into this window, or type its path."
                : $"I can't find {path}. Check the name and try again.");
        }
    }

    // Terminals paste dragged files as 'quoted' paths, as file:// addresses, or with spaces escaped as "\ ".
    private static string DraggedPath(string line)
    {
        var path = line.Trim();
        if (path.Length >= 2 && path[0] is '"' or '\'' && path[^1] == path[0])
        {
            return path[1..^1];
        }

        if (path.StartsWith("file://", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(path, UriKind.Absolute, out var uri))
        {
            return uri.LocalPath;
        }

        return OperatingSystem.IsWindows() ? path : EscapedCharacter().Replace(path, "$1");
    }

    [GeneratedRegex(@"\\(.)")]
    private static partial Regex EscapedCharacter();

    private sealed record Options(
        IReadOnlyList<string> Files,
        string? Output,
        string? Report,
        bool Focus = false,
        string? GitFrom = null,
        string? GitTo = null)
    {
        public static bool TryParse(string[] args, out Options options, out string problem)
        {
            options = null!;
            var files = new List<string>();
            string? report = null, git = null;
            var focus = false;
            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--focus":
                        focus = true;
                        break;
                    case "--report" or "--git" when i + 1 == args.Length || args[i + 1].StartsWith("--"):
                        problem = $"{args[i]} needs a value.";
                        return false;
                    case "--report":
                        report = args[++i];
                        break;
                    case "--git":
                        git = args[++i];
                        break;
                    case var unknown when unknown.StartsWith('-') && unknown.Length > 1:
                        problem = $"Unknown option {unknown}.";
                        return false;
                    default:
                        files.Add(args[i]);
                        break;
                }
            }

            if (git is not null)
            {
                var commits = git.Split("..");
                if (commits.Length > 2 || commits.Any(commit => commit.Length == 0))
                {
                    problem = $"--git takes a commit, or two commits written as <old>..<new>; got {git}.";
                    return false;
                }

                if (files.Count is < 1 or > 2)
                {
                    problem = "--git compares one file: give the file, and optionally where to save the picture.";
                    return false;
                }

                options = new Options([files[0]], files.ElementAtOrDefault(1), report, focus, commits[0], commits.ElementAtOrDefault(1));
                problem = "";
                return true;
            }

            if (files.Count is < 2 or > 3)
            {
                problem = "Give the old file and the new file, and optionally where to save the picture.";
                return false;
            }

            options = new Options([files[0], files[1]], files.ElementAtOrDefault(2), report, focus);
            problem = "";
            return true;
        }
    }
}
