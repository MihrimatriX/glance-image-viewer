using Glance.Core;

namespace Glance.Core.Tests;

public sealed class LaunchArgumentsTests : IDisposable
{
    // Next to the tests rather than in %TEMP%: a relative path needs the same drive as the working directory.
    private readonly string _dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "launch " + Guid.NewGuid().ToString("N"))).FullName;
    private readonly string _photo;

    public LaunchArgumentsTests()
    {
        _photo = Path.Combine(_dir, "my photo.jpg");
        File.WriteAllText(_photo, "x");
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Relative_path_is_resolved_before_the_app_leaves_the_folder()
    {
        var relative = Path.GetRelativePath(Environment.CurrentDirectory, _photo);
        Assert.False(Path.IsPathFullyQualified(relative));

        Assert.Equal(_photo, LaunchArguments.FirstExistingPath($"\"{relative}\""));
    }

    [Fact]
    public void Skips_the_exe_and_missing_files()
    {
        var exe = Path.Combine(_dir, "Glance.exe");
        File.WriteAllText(exe, "x");

        Assert.Equal(_photo, LaunchArguments.FirstExistingPath($"\"{exe}\" --flag missing.jpg \"{_photo}\""));
        Assert.Equal(_dir, LaunchArguments.FirstExistingPath($"\"{_dir}\""));
        Assert.Null(LaunchArguments.FirstExistingPath($"\"{exe}\""));
        Assert.Null(LaunchArguments.FirstExistingPath(null));
    }
}
