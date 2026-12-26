using System.Text.RegularExpressions;

namespace Glance.Core;

public static class LaunchArguments
{
    /// <summary>
    /// Full path of the first token that is an existing file or folder; the command line may or may not start with the exe.
    /// Resolved here because the app leaves the working directory right after startup.
    /// </summary>
    public static string? FirstExistingPath(string? commandLine) =>
        commandLine is null ? null
        : Regex.Matches(commandLine, "\"([^\"]*)\"|(\\S+)")
            .Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value)
            .Where(t => !t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && (File.Exists(t) || Directory.Exists(t)))
            .Select(Path.GetFullPath)
            .FirstOrDefault();
}
