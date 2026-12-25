using System.Runtime.CompilerServices;
using ImageMagick;
using ImageMagick.Configuration;

namespace Glance.Imaging;

/// <summary>How much one untrusted file may make ImageMagick allocate. Set per process (viewer vs. thumbnail host).</summary>
public sealed record MagickLimits(ulong MaxSide, ulong ListLength, ulong? MemoryBytes, ulong DiskBytes)
{
    /// <summary>The viewer: PSB's own maximum side; memory at Magick's default (half of RAM), then at most 16 GB of disk cache.</summary>
    public static readonly MagickLimits Viewer = new(300_000, 10_000, null, 16UL << 30);

    /// <summary>Explorer's thumbnail host runs on every file in a folder someone opens: much tighter, failures just show the icon.</summary>
    public static readonly MagickLimits Thumbnail = new(65_536, 1_000, 512UL << 20, 2UL << 30);
}

/// <summary>
/// Security policy and resource limits for every Magick call. ImageMagick reads its policy once, on first
/// use, and silently ignores a later <c>Initialize</c> — so every entry point into Magick calls
/// <see cref="EnsureInitialized"/> before touching a Magick type.
/// </summary>
public static class MagickSetup
{
    // Ghostscript (PS/EPS/PDF/AI/XPS) runs as an external process if the user has it installed; MVG/MSVG/MSL/TEXT and the
    // URL coders can read local files or the network from inside an image. None of them is a format Glance opens through
    // Magick: PDF/AI go to Windows' PDF renderer and EPS shows its embedded preview instead.
    // MIFF/MPC, PICT/MAC, ASE, MAT and WMF/EMF are only ever reached by content sniffing under a borrowed extension; Glance
    // offers none of them, and their readers keep turning up in security advisories.
    // ImageMagick's own defaults (EPHEMERAL, MVG, MSL, @file and |pipe paths) are repeated here because this replaces them.
    private const string Policy = """
        <policymap>
          <policy domain="coder" rights="none" pattern="{EPHEMERAL,MVG,MSVG,MSL,TEXT,TXT,URL,HTTP,HTTPS,FTP,PS,PS2,PS3,EPS,EPI,EPSI,EPSF,EPT,PDF,PDFA,XPS,AI}" />
          <policy domain="coder" rights="none" pattern="{MIFF,MPC,CACHE,PICT,PCT,MAC,ASE,ASEPRITE,MAT,EMF,WMF,WMZ}" />
          <policy domain="delegate" rights="none" pattern="*" />
          <policy domain="path" rights="none" pattern="@*" />
          <policy domain="path" rights="none" pattern="|*" />
        </policymap>
        """;

    // Delegates are external programs ImageMagick runs by bare name: every SVG, for one, tries "inkscape" before the built-in
    // renderer, and Windows looks for that name in the working directory too. The policy above alone would turn that attempt
    // into an error and fail the SVG; without an entry to look up ImageMagick goes straight to its own renderer. The list
    // can't be empty, though: ImageMagick would fall back to its compiled-in one. This entry matches no format.
    private const string Delegates = """
        <delegatemap>
          <delegate decode="glance:none" command="none" />
        </delegatemap>
        """;

    private static readonly Lock Gate = new();
    private static volatile bool _initialized;

    /// <summary>Limits applied at initialization. Set before the first Magick call; later changes have no effect.</summary>
    public static MagickLimits Limits { get; set; } = MagickLimits.Viewer;

    /// <summary>
    /// Root data folder for ImageMagick configuration and temporary pixel cache (kept inside the app's own root folder).
    /// Set before the first Magick call (e.g. by the thumbnail DLL, whose host process is dllhost.exe); later changes have no effect.
    /// </summary>
    public static string DataDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "data");

    public static (string ConfigDirectory, string TempDirectory) ResolveDirectories(string dataDirectory, string? processPath)
    {
        var host = Path.GetFileNameWithoutExtension(processPath);
        if (string.IsNullOrWhiteSpace(host))
            host = "host";
        return (Path.Combine(dataDirectory, "magick", host), Path.Combine(dataDirectory, "temp", host));
    }

    public static void EnsureInitialized()
    {
        if (_initialized)
            return;
        lock (Gate)
        {
            if (_initialized)
                return;
            Initialize(Limits, DataDirectory);
            _initialized = true;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Initialize(MagickLimits limits, string dataDirectory)
    {
        var config = ConfigurationFiles.Default;
        config.Policy.Data = Policy;
        config.Delegates.Data = Delegates;

        // Initialize(config, path) leaves existing files alone, so an older policy would win: write them ourselves.
        // One folder per process kind, each file replaced atomically only when changed, so the viewer and the
        // thumbnail host never read a half-written file and never write to %TEMP%.
        var (configDir, tempDir) = ResolveDirectories(dataDirectory, Environment.ProcessPath);
        Directory.CreateDirectory(configDir);
        foreach (var file in config.All)
        {
            var target = Path.Combine(configDir, file.FileName);
            if (FileMatches(target, file.Data))
                continue;
            var temp = $"{target}.{Environment.ProcessId}.tmp";
            try
            {
                File.WriteAllText(temp, file.Data);
                File.Move(temp, target, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (!FileMatches(target, file.Data))
                    throw;
            }
            finally
            {
                try
                {
                    if (File.Exists(temp))
                        File.Delete(temp);
                }
                catch (IOException)
                {
                }
            }
        }

        Directory.CreateDirectory(tempDir);
        MagickNET.SetTempDirectory(tempDir);
        MagickNET.Initialize(configDir);

        ResourceLimits.Width = limits.MaxSide;
        ResourceLimits.Height = limits.MaxSide;
        ResourceLimits.ListLength = limits.ListLength;
        if (limits.MemoryBytes is { } memory)
            ResourceLimits.Memory = memory;
        ResourceLimits.Disk = limits.DiskBytes;
        // ponytail: no ResourceLimits.Time — ImageMagick measures it once per process, not per image, so a viewer left open
        // would eventually fail every decode. Per-decode time limits belong with cancellation (Progress event).
    }

    private static bool FileMatches(string path, string expected)
    {
        try
        {
            return File.Exists(path) && string.Equals(File.ReadAllText(path), expected, StringComparison.Ordinal);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
