using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using Glance.Imaging;
using ImageMagick;

namespace Glance.Imaging.Tests;

public class MagickSecurityTests
{
    // Tests build images with Magick before any decoder runs; the policy must be in place before that first call.
    [ModuleInitializer]
    internal static void InitializeMagickFirst() => MagickSetup.EnsureInitialized();

    private static readonly DecoderRouter Router = new([new MagickDecoder()]);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Magick_config_and_temp_live_inside_app_data_directory()
    {
        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "data"), MagickSetup.DataDirectory);

        var (configDir, tempDir) = MagickSetup.ResolveDirectories(MagickSetup.DataDirectory, Environment.ProcessPath);
        Assert.True(File.Exists(Path.Combine(configDir, "policy.xml")));
        Assert.True(Directory.Exists(tempDir));

        var actualTemp = MagickNET.GetEnvironmentVariable("MAGICK_TEMPORARY_PATH");
        Assert.NotNull(actualTemp);
        Assert.Equal(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(tempDir)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(actualTemp)),
            ignoreCase: true);
    }

    [Fact]
    public async Task PostScript_disguised_as_psd_is_refused_by_policy()
    {
        // Without the policy ImageMagick sniffs the content and hands it to Ghostscript, if installed.
        using var file = new MemoryStream("%!PS-Adobe-3.0\n10 10 moveto (hi) show showpage\n"u8.ToArray());

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => Router.DecodeAsync(file, ".psd", new DecodeOptions(), Ct));
        Assert.Contains("security policy", ex.InnerException!.ToString());
    }

    [Theory]
    [InlineData("id=ImageMagick  version=1.0\nclass=DirectClass colors=0\ncolumns=1 rows=1 depth=8\n\f\n:\u001a")]   // MIFF
    [InlineData("MATLAB 5.0 MAT-file, Platform: PCWIN64, Created on: Mon Jan  1 00:00:00 2024")]
    public async Task Format_glance_does_not_offer_is_refused_under_a_borrowed_extension(string content)
    {
        using var file = new MemoryStream([.. Encoding.ASCII.GetBytes(content), .. new byte[512]]);

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => Router.DecodeAsync(file, ".psd", new DecodeOptions(), Ct));
        Assert.Contains("security policy", ex.InnerException!.ToString());
    }

    [Fact]
    public async Task Svg_does_not_run_a_program_planted_in_the_working_directory()
    {
        // ImageMagick used to look up "inkscape" by bare name for every SVG, and Windows tries the working directory too.
        // The planted program is a .NET host that finds no app to run: it exits at once, but leaves a trace file.
        var dir = Directory.CreateTempSubdirectory("glance-planted-").FullName;
        var trace = Path.Combine(dir, "trace.txt");
        var planted = Path.Combine(dir, "inkscape.exe");
        var workingDirectory = Environment.CurrentDirectory;
        string[] names = ["DOTNET_HOST_TRACE", "DOTNET_HOST_TRACEFILE", "COREHOST_TRACE", "COREHOST_TRACEFILE"];   // .NET 10+, older
        try
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, "Glance.Imaging.Tests.exe"), planted);
            foreach (var name in names)
                Environment.SetEnvironmentVariable(name, name.EndsWith("FILE", StringComparison.Ordinal) ? trace : "1");
            Environment.CurrentDirectory = dir;

            using (var control = Process.Start(new ProcessStartInfo(planted) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true })!)
            {
                await control.StandardError.ReadToEndAsync(Ct);
                await control.WaitForExitAsync(Ct);
            }
            Assert.True(File.Exists(trace), "the planted program leaves no trace, so this test would prove nothing");
            File.Delete(trace);

            using var svg = new MemoryStream("""<svg xmlns="http://www.w3.org/2000/svg" width="8" height="8"><rect width="8" height="8" fill="#00ff00"/></svg>"""u8.ToArray());
            var image = await Router.DecodeAsync(svg, ".svg", new DecodeOptions(), Ct);

            Assert.Equal((8, 8), (image.Width, image.Height));
            Assert.False(File.Exists(trace), "decoding an SVG started inkscape.exe from the working directory");
        }
        finally
        {
            Environment.CurrentDirectory = workingDirectory;
            foreach (var name in names)
                Environment.SetEnvironmentVariable(name, null);
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Image_wider_than_the_limit_is_refused()
    {
        var side = MagickLimits.Viewer.MaxSide + 1;
        using var file = new MemoryStream([.. Encoding.ASCII.GetBytes($"P5\n{side} 1\n255\n"), .. new byte[side]]);

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => Router.DecodeAsync(file, ".pgm", new DecodeOptions(64, 64), Ct));
        Assert.Contains("exceeds limit", ex.InnerException!.ToString());
    }
}
