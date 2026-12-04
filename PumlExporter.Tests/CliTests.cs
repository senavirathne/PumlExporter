using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;

namespace PumlExporter.Tests;

public sealed class CliTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("pumlexporter-").FullName;

    public void Dispose()
    {
        // git makes its object files read-only, and Windows won't delete read-only files.
        foreach (var file in Directory.EnumerateFiles(_folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Saves_the_picture_next_to_the_new_file()
    {
        var (oldFile, newFile) = WriteSvgs();

        var (exitCode, output, _) = Run(oldFile, newFile);

        Assert.Equal(0, exitCode);
        var picture = Path.Combine(_folder, "new.changes.svg");
        Assert.Contains(picture, output);
        Assert.Contains("Classes: 1 added", XDocument.Load(picture).Root!.Value);
    }

    [Fact]
    public void Saves_the_picture_where_asked()
    {
        var (oldFile, newFile) = WriteSvgs();
        var picture = Path.Combine(_folder, "out", "picture.svg");
        Directory.CreateDirectory(Path.GetDirectoryName(picture)!);

        Assert.Equal(0, Run(oldFile, newFile, picture).ExitCode);

        Assert.True(File.Exists(picture));
        Assert.False(File.Exists(Path.Combine(_folder, "new.changes.svg")));
    }

    [Fact]
    public void Writes_a_report_in_the_format_its_name_asks_for()
    {
        var (oldFile, newFile) = WriteSvgs();
        var markdown = Path.Combine(_folder, "changes.md");
        var json = Path.Combine(_folder, "changes.json");

        Assert.Equal(0, Run(oldFile, newFile, "--report", markdown).ExitCode);
        Assert.Equal(0, Run(oldFile, newFile, "--report", json).ExitCode);

        Assert.Contains("## Added classes\n\n- `Payment`", File.ReadAllText(markdown));
        using var report = JsonDocument.Parse(File.ReadAllText(json));
        Assert.Equal("Payment", report.RootElement.GetProperty("addedClasses")[0].GetString());
    }

    [Fact]
    public void Saves_a_merged_puml_for_text_diagrams()
    {
        var oldFile = Write("old.puml", "@startuml\nclass Order {\n    + Id : int\n}\n@enduml\n");
        var newFile = Write("new.puml", "@startuml\nclass Order {\n    + Id : int\n}\nclass Payment\n@enduml\n");

        Assert.Equal(0, Run(oldFile, newFile).ExitCode);

        Assert.Contains("class Payment <<added>>", File.ReadAllText(Path.Combine(_folder, "new.changes.puml")));
    }

    [Fact]
    public void Focus_option_draws_only_the_changed_classes()
    {
        var (oldFile, newFile) = WriteSvgs();

        Assert.Equal(0, Run(oldFile, newFile, "--focus").ExitCode);

        var picture = File.ReadAllText(Path.Combine(_folder, "new.changes.svg"));
        Assert.Contains("class=\"tile added\"", picture);
        Assert.DoesNotContain("class=\"panel after\"", picture);
    }

    [Theory]
    [InlineData("only-one-file.svg")]
    [InlineData("a.svg", "b.svg", "c.svg", "d.svg")]
    [InlineData("a.svg", "b.svg", "--colour")]
    [InlineData("a.svg", "b.svg", "--report")]
    [InlineData("a.svg", "--git")]
    public void Explains_usage_when_the_arguments_do_not_fit(params string[] args)
    {
        var (exitCode, _, error) = Run(args);

        Assert.Equal(2, exitCode);
        Assert.Contains("Usage:", error);
    }

    [Fact]
    public void Shows_help()
    {
        var (exitCode, output, _) = Run("--help");

        Assert.Equal(0, exitCode);
        Assert.Contains("Usage:", output);
    }

    [Fact]
    public void Reports_a_missing_file()
    {
        var (_, newFile) = WriteSvgs();
        var missing = Path.Combine(_folder, "missing.svg");

        var (exitCode, _, error) = Run(missing, newFile);

        Assert.Equal(1, exitCode);
        Assert.Contains(missing, error);
    }

    [Fact]
    public void Names_the_file_that_is_not_a_diagram()
    {
        var (oldFile, _) = WriteSvgs();
        var notes = Write("notes.txt", "shopping list");

        var (exitCode, _, error) = Run(oldFile, notes);

        Assert.Equal(1, exitCode);
        Assert.Contains("notes.txt", error);
    }

    [Fact]
    public void Refuses_to_compare_a_picture_with_a_text_diagram()
    {
        var (oldFile, _) = WriteSvgs();
        var puml = Write("new.puml", "@startuml\nclass Order\n@enduml\n");

        var (exitCode, _, error) = Run(oldFile, puml);

        Assert.Equal(1, exitCode);
        Assert.Contains("same kind", error);
    }

    [Fact]
    public void Guided_mode_asks_for_both_files_and_saves_a_picture_and_a_report()
    {
        var (oldFile, newFile) = WriteSvgs();

        var (exitCode, output, _) = RunWithInput($"{oldFile}\n{newFile}\n\n");

        Assert.Equal(0, exitCode);
        Assert.Contains("Step 1 of 2", output);
        Assert.Contains("Step 2 of 2", output);
        Assert.True(File.Exists(Path.Combine(_folder, "new.changes.svg")));
        Assert.True(File.Exists(Path.Combine(_folder, "new.changes.md")));
    }

    [Fact]
    public void Guided_mode_asks_again_for_a_file_it_cannot_find()
    {
        var (oldFile, newFile) = WriteSvgs();

        var (exitCode, output, _) = RunWithInput($"{Path.Combine(_folder, "typo.svg")}\n{oldFile}\n{newFile}\n");

        Assert.Equal(0, exitCode);
        Assert.Contains("can't find", output);
    }

    [Fact]
    public void Guided_mode_understands_dragged_paths_with_quotes_and_escaped_spaces()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "my diagrams"));
        var oldFile = Write(Path.Combine("my diagrams", "old.svg"), Svg.Diagram(Svg.Class("Order")).ToString());
        var newFile = Write(Path.Combine("my diagrams", "new.svg"), Svg.Diagram(Svg.Class("Order"), Svg.Class("Payment")).ToString());
        var escaped = OperatingSystem.IsWindows() ? $"\"{newFile}\"" : newFile.Replace(" ", "\\ ");

        var (exitCode, _, error) = RunWithInput($"'{oldFile}'\n{escaped}\n");

        Assert.True(exitCode == 0, error);
        Assert.True(File.Exists(Path.Combine(_folder, "my diagrams", "new.changes.svg")));
    }

    [Fact]
    public void Compares_a_file_between_two_commits_or_with_the_working_copy()
    {
        var diagram = Write("diagram.svg", Svg.Diagram(Svg.Class("Order")).ToString());
        Git("init", "-q");
        Git("add", ".");
        Git("commit", "-q", "-m", "first");
        File.WriteAllText(diagram, Svg.Diagram(Svg.Class("Order"), Svg.Class("Payment")).ToString());
        Git("commit", "-q", "-am", "second");
        File.WriteAllText(diagram, Svg.Diagram(Svg.Class("Order"), Svg.Class("Payment"), Svg.Class("Refund")).ToString());
        var betweenCommits = Path.Combine(_folder, "between.md");
        var withWorkingCopy = Path.Combine(_folder, "working.md");

        Assert.Equal(0, Run(diagram, "--git", "HEAD~1..HEAD", "--report", betweenCommits).ExitCode);
        Assert.Equal(0, Run(diagram, "--git", "HEAD", "--report", withWorkingCopy).ExitCode);

        Assert.Contains("- `Payment`", File.ReadAllText(betweenCommits));
        Assert.DoesNotContain("Refund", File.ReadAllText(betweenCommits));
        Assert.Contains("- `Refund`", File.ReadAllText(withWorkingCopy));
        Assert.True(File.Exists(Path.Combine(_folder, "diagram.changes.svg")));
    }

    [Fact]
    public void Passes_on_what_git_says_when_a_commit_is_unknown()
    {
        var diagram = Write("diagram.svg", Svg.Diagram(Svg.Class("Order")).ToString());
        Git("init", "-q");

        var (exitCode, _, error) = Run(diagram, "--git", "no-such-branch");

        Assert.Equal(1, exitCode);
        Assert.Contains("no-such-branch", error);
    }

    private (string OldFile, string NewFile) WriteSvgs() =>
        (Write("old.svg", Svg.Diagram(Svg.Class("Order", "Id : int")).ToString()),
         Write("new.svg", Svg.Diagram(Svg.Class("Order", "Id : int"), Svg.Class("Payment")).ToString()));

    private string Write(string name, string content)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static (int ExitCode, string Output, string Error) Run(params string[] args) => RunWithInput("", args);

    private static (int ExitCode, string Output, string Error) RunWithInput(string input, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var exitCode = Cli.Run(args, new StringReader(input), output, error);
        return (exitCode, output.ToString(), error.ToString());
    }

    private void Git(params string[] args)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = _folder, RedirectStandardError = true, RedirectStandardOutput = true };
        foreach (var arg in new[] { "-c", "user.name=Test", "-c", "user.email=test@example.com", "-c", "commit.gpgsign=false" }.Concat(args))
        {
            start.ArgumentList.Add(arg);
        }

        using var git = Process.Start(start)!;
        var error = git.StandardError.ReadToEnd();
        git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        Assert.True(git.ExitCode == 0, error);
    }
}
