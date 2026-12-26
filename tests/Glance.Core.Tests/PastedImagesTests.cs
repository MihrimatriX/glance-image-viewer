using Glance.Core;

namespace Glance.Core.Tests;

public sealed class PastedImagesTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 6, 30, 12, 0, 0, DateTimeKind.Utc);
    private readonly string _dir = Directory.CreateTempSubdirectory("glance-paste-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Deletes_only_pastes_unchanged_for_longer_than_the_limit()
    {
        var old = Touch("clipboard-20260501-120000.png", PastedImages.MaxAge + TimeSpan.FromHours(1));
        var recent = Touch("clipboard-20260629-120000.png", TimeSpan.FromDays(1));
        var editedLately = Touch("clipboard-20250101-120000.png", TimeSpan.FromDays(2));

        PastedImages.DeleteOld(_dir, Now);

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(editedLately));   // the age counts from the last change, not from the name
    }

    [Fact]
    public void Leaves_files_with_other_names_alone()
    {
        var saved = Touch("holiday.png", TimeSpan.FromDays(400));
        var export = Touch("clipboard-20250101-120000.jpg", TimeSpan.FromDays(400));

        PastedImages.DeleteOld(_dir, Now);

        Assert.True(File.Exists(saved));
        Assert.True(File.Exists(export));
    }

    [Fact]
    public void New_pastes_go_where_the_cleanup_looks()
    {
        var path = PastedImages.NewPath(new DateTime(2026, 6, 30, 9, 8, 7));

        Assert.Equal(PastedImages.Folder, Path.GetDirectoryName(path));
        var moved = Path.Combine(_dir, Path.GetFileName(path));
        File.WriteAllText(moved, "x");
        PastedImages.DeleteOld(_dir, DateTime.UtcNow + PastedImages.MaxAge + TimeSpan.FromDays(1));
        Assert.False(File.Exists(moved));
    }

    [Fact]
    public void Missing_folder_is_fine() => PastedImages.DeleteOld(Path.Combine(_dir, "none"), Now);

    private string Touch(string name, TimeSpan age)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, "x");
        File.SetLastWriteTimeUtc(path, Now - age);
        return path;
    }
}
