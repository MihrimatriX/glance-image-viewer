using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using Glance.Core;
using Glance.Imaging;
using Microsoft.UI.Dispatching;
using Microsoft.Windows.ApplicationModel.Resources;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Glance.App;

public enum ViewState { Welcome, Loading, Ready, Unsupported, Corrupt, EmptyFolder }

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private static readonly TimeSpan SpinnerDelay = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan UndoWindow = TimeSpan.FromSeconds(5);

    private readonly ImageLoader _loader;
    private readonly DecoderRouter _router;
    private readonly FolderNavigator _nav = new(ImageFormats.IsSupported);
    private readonly DispatcherQueue _ui = DispatcherQueue.GetForCurrentThread();
    private readonly DispatcherQueueTimer _undoTimer;
    private CancellationTokenSource _loadCts = new(), _prefetchCts = new();
    private int _direction;
    private string? _pendingDelete;
    private (string Path, int Page)? _fullRequested;
    private bool _loading;

    public MainViewModel(ImageLoader loader, DecoderRouter router)
    {
        _loader = loader;
        _router = router;
        var initial = Settings.Load();
        _nav.SetSort(initial.SortBy, initial.SortDescending);
        ShowFilmStrip = initial.ShowFilmStrip;
        _nav.Changed += (_, _) => _ui.TryEnqueue(() => { RefreshFilm(); UpdatePosition(); });
        _undoTimer = _ui.CreateTimer();
        _undoTimer.Interval = UndoWindow;
        _undoTimer.IsRepeating = false;
        _undoTimer.Tick += (_, _) => _ = CommitPendingDeleteAsync();
        LoadRecent();
        _loader.Evicted += path => MarkReady(path, _loader.IsCached(path));
    }

    [ObservableProperty] public partial LoadedImage? Image { get; private set; }
    [ObservableProperty] public partial ViewState State { get; private set; } = ViewState.Welcome;
    [ObservableProperty] public partial bool ShowSpinner { get; private set; }
    [ObservableProperty] public partial string? StatusMessage { get; private set; }
    [ObservableProperty] public partial string? FileName { get; private set; }
    [ObservableProperty] public partial string? Position { get; private set; }
    [ObservableProperty] public partial string? UndoMessage { get; private set; }
    [ObservableProperty] public partial ImageInfo? Info { get; private set; }
    [ObservableProperty] public partial PhotoMetadata? Photo { get; private set; }
    [ObservableProperty] public partial int PageIndex { get; private set; }
    [ObservableProperty] public partial int PageCount { get; private set; } = 1;
    [ObservableProperty] public partial string? PagePosition { get; private set; }
    [ObservableProperty] public partial bool ShowFilmStrip { get; set; } = true;

    public bool IsWelcome => State == ViewState.Welcome;
    public bool HasMultiplePages => PageCount > 1;
    public string? CurrentPath => _nav.Current;

    /// <summary>+1 after moving forward, -1 backward, 0 for a fresh open — drives the slide transition.</summary>
    public int LastDirection => _direction;

    partial void OnStateChanged(ViewState value)
    {
        OnPropertyChanged(nameof(IsWelcome));
        StatusMessage = value switch
        {
            ViewState.Unsupported => Strings.Get("Status_Unsupported"),
            ViewState.Corrupt => Strings.Get("Status_Corrupt"),
            ViewState.EmptyFolder => Strings.Get("Status_EmptyFolder"),
            _ => null,
        };
    }

    partial void OnPageCountChanged(int value) => OnPropertyChanged(nameof(HasMultiplePages));

    public void SetSort(SortBy sortBy, bool descending)
    {
        _nav.SetSort(sortBy, descending);
        RefreshFilm();
        UpdatePosition();
    }

    /// <summary>Opens a file, or the first image of a folder.</summary>
    public async Task OpenAsync(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                var first = await Task.Run(() => Directory.EnumerateFiles(path).Where(ImageFormats.IsSupported)
                    .Order(Comparer<string>.Create((a, b) => NaturalStringComparer.Instance.Compare(Path.GetFileName(a), Path.GetFileName(b))))
                    .FirstOrDefault());
                if (first is null)
                {
                    SetEmpty();
                    return;
                }
                path = first;
            }
            await Task.Run(() => _nav.Open(path));
            RefreshFilm();
            AddRecent(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Cannot list folder of {path}", ex);
        }
        _direction = 0;
        await ShowAsync(path, page: 0);
        _ = WarmUpMagickIfNeededAsync(path);
    }

    // After the first pixel: if this folder has HEIC/WebP/…, load Magick now so the first one opens without the native-load stall.
    // Folders without such files never pay its memory.
    private static Task WarmUpMagickIfNeededAsync(string path) => Task.Run(() =>
    {
        if (Path.GetDirectoryName(path) is { } dir && Directory.EnumerateFiles(dir).Any(ImageFormats.IsMagickRouted))
            MagickDecoder.WarmUp();
    });

    public Task NextAsync() => MoveAsync(+1);
    public Task PreviousAsync() => MoveAsync(-1);
    public Task FirstAsync() => Go(_nav.MoveFirst(), +1);
    public Task LastAsync() => Go(_nav.MoveLast(), -1);

    public Task NextPageAsync() => GoToPageAsync(PageIndex + 1);
    public Task PreviousPageAsync() => GoToPageAsync(PageIndex - 1);

    public Task GoToPageAsync(int page)
    {
        if (CurrentPath is not { } path || PageCount <= 1 || page < 0 || page >= PageCount || page == PageIndex)
            return Task.CompletedTask;
        _direction = 0;
        return ShowAsync(path, page);
    }

    private Task MoveAsync(int offset) => Go(_nav.Move(offset), Math.Sign(offset));

    private Task Go(string? path, int direction)
    {
        if (path is null)
            return Task.CompletedTask;
        _direction = direction;
        return ShowAsync(path, page: 0);
    }

    private async Task ShowAsync(string path, int page = 0)
    {
        // Aggressive cancellation: a new navigation kills the previous load and its prefetch immediately.
        await _loadCts.CancelAsync();
        await _prefetchCts.CancelAsync();
        _loadCts = new();
        var ct = _loadCts.Token;

        FileName = Path.GetFileName(path);
        UpdatePosition();
        if (State != ViewState.Ready)
            State = ViewState.Loading;   // leave Welcome/error screens at once; a ready image stays up until the next one swaps in
        _loading = true;
        _ = ShowSpinnerLaterAsync(ct);

        try
        {
            var image = await _loader.LoadAsync(path, full: false, ct, page);
            if (page == 0)
                MarkReady(path, true);
            _loader.Current = image;
            _fullRequested = null;
            PageIndex = image.PageIndex;
            PageCount = image.PageCount;
            PagePosition = image.PageCount > 1 ? $"{image.PageIndex + 1} / {image.PageCount}" : null;
            Image = image;
            State = ViewState.Ready;
            Info = ImageInfo.From(path, image);
            if (page == 0)
                _ = LoadMetadataAsync(path, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (NotSupportedException)
        {
            ShowError(ViewState.Unsupported, path);
        }
        catch (Exception ex)
        {
            Log.Error($"Open failed: {path}", ex);
            ShowError(ViewState.Corrupt, path);
        }
        finally
        {
            if (!ct.IsCancellationRequested)
            {
                _loading = false;
                ShowSpinner = false;
            }
        }

        _prefetchCts = new();
        _ = PrefetchAsync(_direction, _prefetchCts.Token);
    }

    private async Task LoadMetadataAsync(string path, CancellationToken ct)
    {
        Photo = null;
        try
        {
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            var meta = await Task.Run(() =>
            {
                using var file = File.OpenRead(path);
                return PhotoMetadata.Read(file, culture);
            }, ct);
            if (!ct.IsCancellationRequested)
                Photo = meta;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (IOException ex)
        {
            Log.Error($"Metadata read failed: {path}", ex);
        }
    }

    private void ShowError(ViewState state, string path)
    {
        Image = null;
        _loader.Current = null;
        PageIndex = 0;
        PageCount = 1;
        PagePosition = null;
        Info = ImageInfo.From(path, null);
        State = state;
    }

    private async Task ShowSpinnerLaterAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(SpinnerDelay, ct);
            // A fast (cached) load may have finished during the delay: only show the ring if still loading.
            ShowSpinner = _loading;
        }
        catch (OperationCanceledException)
        {
        }
    }

    // Sequential, so neighbours never compete with each other; cancelled as soon as the user navigates.
    // Stops after half the cache budget, so a long look-ahead never evicts its own work on low-memory machines.
    private async Task PrefetchAsync(int direction, CancellationToken ct)
    {
        long loaded = 0;
        foreach (var offset in Prefetch.Order(direction))
        {
            if (ct.IsCancellationRequested || loaded > _loader.BudgetBytes / 2)
                return;
            if (_nav.Peek(offset) is not { } path)
                continue;
            try
            {
                loaded += (await _loader.LoadAsync(path, full: false, ct)).SizeBytes;
                MarkReady(path, true);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Not an error yet — it becomes one only if the user navigates there.
                Debug.WriteLine($"Prefetch failed for {path}: {ex.Message}");
            }
        }
    }

    /// <summary>Called when zoom passes the decoded resolution: swaps in a full-resolution decode, keeping the viewport.</summary>
    public async Task LoadFullResolutionAsync()
    {
        if (Image is not { IsFull: false } current || _fullRequested == (current.Path, current.PageIndex)
            || Math.Max(current.OriginalWidth, current.OriginalHeight) > ImageLoader.MaxBitmapSize)
            return;
        _fullRequested = (current.Path, current.PageIndex);
        var ct = _loadCts.Token;
        try
        {
            var full = await _loader.LoadAsync(current.Path, full: true, ct, current.PageIndex);
            if (Image?.Path == full.Path && Image.PageIndex == full.PageIndex)
            {
                _loader.Current = full;
                Image = full;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Log.Error($"Full-resolution decode failed: {current.Path}", ex);
        }
    }

    public void Reload()
    {
        _loader.Clear();
        if (_nav.Current is { } path)
            _ = ShowAsync(path, PageIndex);
    }

    // ---- Delete with undo: the file only goes to the Recycle Bin when the undo window closes. ----

    public async Task DeleteAsync()
    {
        if (_nav.Current is not { } path || State == ViewState.Welcome)
            return;
        await CommitPendingDeleteAsync();

        _pendingDelete = path;
        UndoMessage = string.Format(System.Globalization.CultureInfo.CurrentCulture, Strings.Get("Toast_Deleted"), Path.GetFileName(path));
        _nav.Remove(path);
        _loader.Forget(path);
        _undoTimer.Start();

        var next = _nav.Move(+1) ?? _nav.Move(-1);
        if (next is null)
            SetEmpty();
        else
        {
            _direction = +1;
            await ShowAsync(next);
        }
    }

    public async Task UndoDeleteAsync()
    {
        if (_pendingDelete is not { } path)
            return;
        _undoTimer.Stop();
        _pendingDelete = null;
        UndoMessage = null;
        _nav.Restore(path);
        _direction = 0;
        await ShowAsync(_nav.MoveTo(path));
    }

    public async Task CommitPendingDeleteAsync()
    {
        if (_pendingDelete is not { } path)
            return;
        _undoTimer.Stop();
        _pendingDelete = null;
        UndoMessage = null;
        try
        {
            await Task.Run(() => RecycleBin.Send(path));
        }
        catch (IOException ex)
        {
            Log.Error("Delete failed", ex);
            _nav.Restore(path);   // it is still there: show it in the list again
        }
    }

    private void SetEmpty()
    {
        Image = null;
        _loader.Current = null;
        FileName = null;
        Info = null;
        PageIndex = 0;
        PageCount = 1;
        PagePosition = null;
        State = ViewState.EmptyFolder;
        UpdatePosition();
    }

    private void UpdatePosition()
    {
        var (index, count) = (_nav.Index, _nav.Count);
        Index = index;
        Position = index >= 0 && count > 0 ? $"{index + 1} / {count}" : null;
    }

    // ---- Clipboard & shell ----

    public async Task CopyImageAsync()
    {
        if (_nav.Current is not { } path || State != ViewState.Ready)
            return;
        try
        {
            // Full-resolution pixels as BMP: any format we can read pastes everywhere, and BMP encoding is instant.
            var bmp = new InMemoryRandomAccessStream();
            await EncodeFullAsync(path, BitmapEncoder.BmpEncoderId, bmp);
            var package = new DataPackage();
            package.SetBitmap(RandomAccessStreamReference.CreateFromStream(bmp));
            package.SetStorageItems(new List<IStorageItem> { await StorageFile.GetFileFromPathAsync(path) });
            Clipboard.SetContent(package);
        }
        catch (Exception ex)
        {
            Log.Error($"Copy image failed: {path}", ex);
        }
    }

    public void CopyPath()
    {
        if (_nav.Current is not { } path)
            return;
        var package = new DataPackage();
        package.SetText(path);
        Clipboard.SetContent(package);
    }

    public void ShowInExplorer()
    {
        if (_nav.Current is { } path)
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"/select,\"{path}\"") { UseShellExecute = false });
    }

    public void Dispose()
    {
        _loadCts.Dispose();
        _prefetchCts.Dispose();
        _nav.Dispose();
        _thumbGate.Dispose();
    }
}

public sealed record ImageInfo(string Name, string Folder, string Dimensions, string FileSize, string Modified, string Format)
{
    public static ImageInfo From(string path, LoadedImage? image)
    {
        var file = new FileInfo(path);
        var exists = file.Exists;
        return new ImageInfo(
            file.Name,
            file.DirectoryName ?? "",
            image is null ? "—" : $"{image.OriginalWidth} × {image.OriginalHeight}",
            exists ? FormatSize(file.Length) : "—",
            exists ? file.LastWriteTime.ToString("g", System.Globalization.CultureInfo.CurrentCulture) : "—",
            file.Extension.TrimStart('.').ToUpperInvariant());
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        _ => $"{bytes / (1024.0 * 1024):0.#} MB",
    };
}

internal static class Strings
{
    private static readonly ResourceLoader Loader = new();

    public static string Get(string key) => Loader.GetString(key);

    public static string Format(string key, string arg) =>
        string.Format(System.Globalization.CultureInfo.CurrentCulture, Get(key), arg);
}
