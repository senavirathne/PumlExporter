using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace PumlExporter;

/// <summary>Reads a file as it was in a git commit.</summary>
internal static class Git
{
    /// <exception cref="IOException">git is missing, or it can't find the commit or the file in it.</exception>
    public static string Show(string commit, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var start = new ProcessStartInfo("git")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardErrorEncoding = Encoding.UTF8,
            ArgumentList = { "-C", Path.GetDirectoryName(fullPath)!, "show", $"{commit}:./{Path.GetFileName(fullPath)}" },
        };

        try
        {
            using var git = Process.Start(start)!;
            var error = git.StandardError.ReadToEndAsync();
            var content = git.StandardOutput.ReadToEnd();
            git.WaitForExit();
            return git.ExitCode == 0
                ? content
                : throw new IOException($"git can't read {path} at {commit}: {error.Result.Trim()}");
        }
        catch (Win32Exception e)
        {
            throw new IOException("--git needs git, which isn't installed or isn't on the PATH.", e);
        }
    }
}
