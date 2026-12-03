using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices.WindowsRuntime;
using CommunityToolkit.Mvvm.ComponentModel;
using Glance.Core;
using Glance.Imaging;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Glance.App;

public sealed partial class FilmItem(string path) : ObservableObject
{
    public string Path { get; } = path;
    public string Name { get; } = System.IO.Path.GetFileName(path);

    [ObservableProperty] public partial ImageSource? Thumb { get; set; }

    /// <summary>The image on screen: the card shows an accent ring.</summary>
    [ObservableProperty] public partial bool IsCurrent { get; set; }

    /// <summary>Thumbnails fade in (OpacityTransition in XAML) instead of popping in.</summary>
    public double ThumbOpacity => Thumb is null ? 0 : 1;

    /// <summary>The dimmed, zoomed copy behind the whole photo.</summary>
    public double BackdropOpacity => Thumb is null ? 0 : 0.45;

    partial void OnThumbChanged(ImageSource? value)
    {
        OnPropertyChanged(nameof(ThumbOpacity));
        OnPropertyChanged(nameof(BackdropOpacity));
    }

    /// <summary>Decoded and on the GPU: opens instantly. Shown as a small dot in the strip.</summary>
    [ObservableProperty] public partial bool IsReady { get; set; }

    internal bool Loading { get; set; }

    // ---------- Gallery ----------
    // The gallery decodes its own, larger thumbnails: the strip and the grid virtualize independently, so neither may drop
    // a picture the other one is still showing.

    [ObservableProperty] public partial ImageSource? GalleryThumb { get; set; }

    public double GalleryThumbOpacity => GalleryThumb is null ? 0 : 1;
    public double GalleryBackdropOpacity => GalleryThumb is null ? 0 : 0.45;

    partial void OnGalleryThumbChanged(ImageSource? value)
    {
        OnPropertyChanged(nameof(GalleryThumbOpacity));
        OnPropertyChanged(nameof(GalleryBackdropOpacity));
    }

    /// <summary>Decode box (physical px) of <see cref="GalleryThumb"/>; a bigger card size reloads it sharper.</summary>
    internal int GalleryBox { get; set; }

    /// <summary>Realized in the grid; a queued decode for a card scrolled away is skipped.</summary>
    internal bool GalleryWanted { get; set; }

    internal bool GalleryLoading { get; set; }
}

public sealed record RecentItem(string Path)
{
    public string Name => System.IO.Path.GetFileName(Path);
    public string Folder => System.IO.Path.GetDirectoryName(Path) ?? "";
}

public sealed partial class MainViewModel
{
    private const int ThumbBox = 160;   // physical px; strip shows them at 64 DIP height
    private const int MaxRecent = 8;
    private readonly SemaphoreSlim _thumbGate = new(2);
    private readonly SemaphoreSlim _galleryGate = new(3);   // a screenful of cards at once: a little more throughput than the strip
    private readonly Dictionary<string, FilmItem> _filmByPath = new(StringComparer.OrdinalIgnoreCase);

    private void MarkReady(string path, bool ready)
    {
        if (_filmByPath.TryGetValue(path, out var item))
            item.IsReady = ready;
    }

    /// <summary>The folder, in navigation order; thumbnails load only for realized (visible) items.</summary>
    public ObservableCollection<FilmItem> Film { get; } = [];

    public ObservableCollection<RecentItem> Recent { get; } = [];

    [ObservableProperty] public partial int Index { get; private set; } = -1;

    public bool HasRecent => Recent.Count > 0;

    private FilmItem? _currentCard;

    private void RefreshFilm()
    {
        var files = _nav.Snapshot();
        if (files.Length == Film.Count && files.Zip(Film).All(p => p.First == p.Second.Path))
            return;
        FilmItem Create(string path) => new(path) { IsReady = _loader.IsCached(path) };
        // A file added, removed or renamed is a few edits: the strip keeps its scroll position and animates the change.
        // A re-sort or another folder rebuilds, which is cheaper than thousands of moves.
        if (!CollectionSync.TrySync(Film, files, f => f.Path, Create, StringComparer.Ordinal))
        {
            var keep = Film.ToDictionary(f => f.Path);
            Film.Clear();
            foreach (var path in files)
                Film.Add(keep.GetValueOrDefault(path) ?? Create(path));
        }
        _filmByPath.Clear();
        foreach (var item in Film)
            _filmByPath[item.Path] = item;
        UpdateCurrentCard();
    }

    partial void OnIndexChanged(int value) => UpdateCurrentCard();

    private void UpdateCurrentCard()
    {
        var item = CurrentPath is { } path ? _filmByPath.GetValueOrDefault(path) : null;
        if (ReferenceEquals(item, _currentCard))
            return;
        if (_currentCard is not null)
            _currentCard.IsCurrent = false;
        _currentCard = item;
        if (item is not null)
            item.IsCurrent = true;
    }

    public async Task GoToAsync(FilmItem item)
    {
        var from = _nav.Index;
        _nav.MoveTo(item.Path);
        _direction = Math.Sign(_nav.Index - from);
        await ShowAsync(item.Path);
    }

    public async Task LoadThumbnailAsync(FilmItem item)
    {
        if (item.Thumb is not null || item.Loading)
            return;
        item.Loading = true;
        await _thumbGate.WaitAsync();
        try
        {
            item.Thumb = await DecodeThumbnailAsync(item.Path, ThumbBox);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Thumbnail failed for {item.Path}: {ex.Message}");   // the strip just shows the placeholder
        }
        finally
        {
            _thumbGate.Release();
            item.Loading = false;
        }
    }

    /// <summary>Gallery card thumbnail at <paramref name="box"/> physical px; reloads only when the card grew past the decoded size.</summary>
    public async Task LoadGalleryThumbnailAsync(FilmItem item, int box)
    {
        if ((item.GalleryThumb is not null && item.GalleryBox >= box) || item.GalleryLoading)
            return;
        item.GalleryLoading = true;
        await _galleryGate.WaitAsync();
        try
        {
            if (!item.GalleryWanted)
                return;   // scrolled away while it waited in the queue
            item.GalleryThumb = await DecodeThumbnailAsync(item.Path, box);
            item.GalleryBox = box;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Gallery thumbnail failed for {item.Path}: {ex.Message}");   // the card keeps its placeholder
        }
        finally
        {
            _galleryGate.Release();
            item.GalleryLoading = false;
        }
    }

    public static void UnloadGalleryThumbnail(FilmItem item)
    {
        item.GalleryWanted = false;
        item.GalleryThumb = null;
        item.GalleryBox = 0;
    }

    /// <summary>Gallery closed: its pictures go, so memory is back to what the strip needs.</summary>
    public void UnloadGallery()
    {
        foreach (var item in Film)
            UnloadGalleryThumbnail(item);
    }

    private async Task<WriteableBitmap> DecodeThumbnailAsync(string path, int box)
    {
        var decoded = await Task.Run(async () =>
        {
            await using var file = File.OpenRead(path);
            return await _router.DecodeAsync(file, Path.GetExtension(path),
                new DecodeOptions(box, box, PreferEmbeddedPreview: true), CancellationToken.None);
        });
        var bitmap = new WriteableBitmap(decoded.Width, decoded.Height);   // premultiplied BGRA, same as ours
        using (var stream = bitmap.PixelBuffer.AsStream())
            await stream.WriteAsync(decoded.Pixels);
        bitmap.Invalidate();
        return bitmap;
    }

    /// <summary>Off-screen items drop their thumbnail so memory follows what's visible, not the folder size.</summary>
    public static void UnloadThumbnail(FilmItem item) => item.Thumb = null;

    private void LoadRecent()
    {
        foreach (var path in Settings.Load().RecentFiles ?? [])
            if (File.Exists(path))
                Recent.Add(new RecentItem(path));
        OnPropertyChanged(nameof(HasRecent));
    }

    private void AddRecent(string path)
    {
        if (Recent.FirstOrDefault(r => string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase)) is { } existing)
            Recent.Remove(existing);
        Recent.Insert(0, new RecentItem(path));
        while (Recent.Count > MaxRecent)
            Recent.RemoveAt(Recent.Count - 1);
        OnPropertyChanged(nameof(HasRecent));
        (Settings.Load() with { RecentFiles = [.. Recent.Select(r => r.Path)] }).Save();
        AddToShellRecent(path);
    }
}
