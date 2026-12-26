namespace Glance.Core;

/// <summary>Images pasted with Ctrl+V. They become files only so the viewer can open them, so they don't stay forever.</summary>
public static class PastedImages
{
    private const string Prefix = "clipboard-";

    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    public static string Folder { get; } = Path.Combine(Settings.DataFolder, "clipboard");

    public static string NewPath(DateTime now) => Path.Combine(Folder, $"{Prefix}{now:yyyyMMdd-HHmmss}.png");

    /// <summary>
    /// Deletes pasted images nobody has changed for <see cref="MaxAge"/>. Saving an edit restarts the clock, and files the
    /// user saved here under a name of their own are left alone.
    /// </summary>
    public static void DeleteOld(string folder, DateTime utcNow)
    {
        try
        {
            if (!Directory.Exists(folder))
                return;
            foreach (var file in new DirectoryInfo(folder).EnumerateFiles(Prefix + "*.png"))
            {
                try
                {
                    if (utcNow - file.LastWriteTimeUtc > MaxAge)
                        file.Delete();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // In use or read-only: the next run tries again.
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("Old pasted images not cleaned up", ex);
        }
    }
}
