using System.Text.Json;
using System.Text.Json.Serialization;

namespace Glance.Core;

public enum AppTheme { System, Light, Dark }

public enum WheelAction { Zoom, Navigate }

public enum SortBy { Name, DateModified, Size }

public sealed record WindowBounds(int X, int Y, int Width, int Height, bool Maximized = false);

/// <summary>All settings are optional; missing or corrupt files fall back to defaults.</summary>
public sealed record Settings(
    bool FirstRunDone = false,
    string[]? RecentFiles = null,
    AppTheme Theme = AppTheme.System,
    WheelAction WheelAction = WheelAction.Zoom,
    bool AmbientLight = true,
    bool ShowFilmStrip = true,
    bool Checkerboard = false,
    int SlideSeconds = 4,
    bool KenBurns = true,
    SortBy SortBy = SortBy.Name,
    bool SortDescending = false,
    WindowBounds? Window = null,
    TransitionKind Transition = TransitionKind.Slide,
    bool ZenMode = false,
    int GallerySize = GalleryLayout.DefaultLevel)
{
    /// <summary>Folder for settings, logs and runtime data: <c>data</c> under the application's own root folder.</summary>
    public static string DataFolder { get; } = Path.Combine(AppContext.BaseDirectory, "data");

    private static string FilePath => Path.Combine(DataFolder, "settings.json");

    public int ClampedSlideSeconds => Math.Clamp(SlideSeconds, 1, 30);

    /// <summary>
    /// Moves settings from the legacy <c>%LOCALAPPDATA%\Glance</c> folder into <see cref="DataFolder"/>
    /// and removes legacy AppData and <c>%TEMP%\Glance</c> leftovers.
    /// </summary>
    public static void MigrateLegacyData()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var legacyData = string.IsNullOrEmpty(localAppData) ? null : Path.Combine(localAppData, "Glance");
        var tempRoot = Path.GetTempPath();
        var legacyTemp = string.IsNullOrEmpty(tempRoot) ? null : Path.Combine(tempRoot, "Glance");
        MigrateLegacyData(DataFolder, legacyData, legacyTemp);
    }

    public static void MigrateLegacyData(string targetDataFolder, string? legacyDataFolder, string? legacyTempFolder)
    {
        var targetFull = NormalizePath(targetDataFolder);

        if (!string.IsNullOrEmpty(legacyDataFolder))
        {
            var legacyFull = NormalizePath(legacyDataFolder);
            if (!PathsOverlap(targetFull, legacyFull) && Directory.Exists(legacyFull))
            {
                var legacySettings = Path.Combine(legacyFull, "settings.json");
                var targetSettings = Path.Combine(targetFull, "settings.json");
                var migrated = true;

                if (File.Exists(legacySettings) && !File.Exists(targetSettings))
                {
                    try
                    {
                        Directory.CreateDirectory(targetFull);
                        File.Copy(legacySettings, targetSettings, overwrite: false);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        migrated = false;
                    }
                }

                if (migrated)
                    TryDeleteDirectory(legacyFull);
            }
        }

        if (!string.IsNullOrEmpty(legacyTempFolder))
        {
            var legacyTempFull = NormalizePath(legacyTempFolder);
            if (!PathsOverlap(targetFull, legacyTempFull) && Directory.Exists(legacyTempFull))
                TryDeleteDirectory(legacyTempFull);
        }
    }

    private static string NormalizePath(string path) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    private static bool PathsOverlap(string a, string b)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(a, b, comparison))
            return true;
        var aWithSep = a + Path.DirectorySeparatorChar;
        var bWithSep = b + Path.DirectorySeparatorChar;
        return a.StartsWith(bWithSep, comparison) || b.StartsWith(aWithSep, comparison);
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort: an external process (e.g. Explorer's thumbnail surrogate) may still hold a handle.
        }
    }

    public static Settings Load(string? path = null)
    {
        var target = path ?? FilePath;
        try
        {
            return File.Exists(target) ? JsonSerializer.Deserialize(File.ReadAllText(target), SettingsJson.Default.Settings) ?? new() : new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Error("Settings unreadable, using defaults", ex);
            return new();
        }
    }

    public void Save(string? path = null)
    {
        var target = path ?? FilePath;
        try
        {
            var dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(target, JsonSerializer.Serialize(this, SettingsJson.Default.Settings));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("Settings not saved", ex);
        }
    }
}

/// <summary>Source-generated: trimming-safe, no reflection.</summary>
[JsonSourceGenerationOptions(UseStringEnumConverter = true, WriteIndented = true)]
[JsonSerializable(typeof(Settings))]
internal sealed partial class SettingsJson : JsonSerializerContext;

/// <summary>Local-only error log (R5: nothing leaves the machine).</summary>
public static class Log
{
    private const long MaxLogBytes = 2L << 20;   // rotate once the log passes 2 MB
    private static readonly Lock Gate = new();

    public static void Error(string message, Exception? ex = null)
    {
        System.Diagnostics.Debug.WriteLine($"{message}: {ex}");
        try
        {
            lock (Gate)
            {
                var dir = Path.Combine(Settings.DataFolder, "logs");
                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, "glance.log");
                if (File.Exists(path) && new FileInfo(path).Length > MaxLogBytes)
                    File.Move(path, Path.Combine(dir, "glance.old.log"), overwrite: true);
                File.AppendAllText(path, $"{DateTime.Now:O} {message}{(ex is null ? "" : $"\n{ex}")}\n");
            }
        }
        catch (Exception logEx) when (logEx is IOException or UnauthorizedAccessException)
        {
            // Logging must never take the app down.
        }
    }
}
