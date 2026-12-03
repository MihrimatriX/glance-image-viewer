using System.Numerics;
using Glance.Core;
using Microsoft.UI.Composition;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Glance.App;

/// <summary>
/// Gallery (G): the whole folder as a grid of cards over a frosted copy of the photo. Cards ripple in from the current image,
/// Ctrl+wheel or + / − resize them, and opening one grows it into the full view with the same hero motion as the film strip.
/// </summary>
public sealed partial class MainWindow
{
    private const double GalleryCardMargin = 4;      // GridViewItem margin in XAML, each side
    private const double GalleryPaddingX = 32;       // GridView padding, both sides
    private const double EntranceMs = 320;
    private static readonly TimeSpan GalleryUnloadDelay = TimeSpan.FromMilliseconds(400);   // after the fade-out, not during it

    private bool _galleryOpen;
    private bool _galleryRipple;   // cards realized while this is on play the entrance
    private int _galleryLevel = GalleryLayout.DefaultLevel;

    private void InitGallery(int level)
    {
        AnimateVisibility(Gallery, new Vector3(0, 24, 0));
        _galleryLevel = GalleryLayout.ClampLevel(level);
        GallerySizeSlider.Maximum = GalleryLayout.CardWidths.Count - 1;
        GallerySizeSlider.Value = _galleryLevel;
        // The grid's ScrollViewer marks wheel input handled; Ctrl+wheel still has to reach us.
        GalleryGrid.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler(Gallery_PointerWheelChanged), handledEventsToo: true);
    }

    private void ToggleGallery()
    {
        if (_galleryOpen)
            CloseGallery();
        else
            OpenGallery();
    }

    private void OpenGallery()
    {
        if (_galleryOpen || ViewModel.Film.Count == 0 || _cropMode)
            return;
        StopSlideshow();
        if (Comparing)
            ToggleCompare();
        if (InfoPanel.Visibility == Visibility.Visible)
            ToggleInfo();

        _galleryOpen = true;
        GalleryButton.IsChecked = true;
        GalleryTitle.Text = FolderName();
        GalleryCount.Text = Strings.Format("Gallery_Count", ViewModel.Film.Count.ToString(System.Globalization.CultureInfo.CurrentCulture));
        _galleryRipple = _uiSettings.AnimationsEnabled;
        Gallery.Visibility = Visibility.Visible;

        // Lay out now, so the cards are sized and in place before the first frame instead of jumping.
        GalleryGrid.UpdateLayout();
        ApplyGallerySize();
        if (CurrentFilmItem() is { } current)
        {
            GalleryGrid.ScrollIntoView(current, ScrollIntoViewAlignment.Default);
            GalleryGrid.UpdateLayout();
        }
        // Cards still realized from the last visit raise no ContainerContentChanging: wake them by hand.
        foreach (var (container, index) in RealizedGalleryCards())
            PrepareGalleryCard(container, index);

        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            _galleryRipple = false;
            FocusGalleryCard(CurrentFilmItem());
        });
    }

    private void CloseGallery()
    {
        if (!_galleryOpen)
            return;
        _galleryOpen = false;
        _galleryRipple = false;
        GalleryButton.IsChecked = false;
        Gallery.Visibility = Visibility.Collapsed;
        Canvas.Focus(FocusState.Programmatic);
        ShowChrome();
        _ = UnloadGalleryLaterAsync();
    }

    /// <summary>The bigger thumbnails go once the grid has faded out (and only if it wasn't reopened meanwhile).</summary>
    private async Task UnloadGalleryLaterAsync()
    {
        await Task.Delay(GalleryUnloadDelay);
        if (!_galleryOpen)
            ViewModel.UnloadGallery();
    }

    private FilmItem? CurrentFilmItem() =>
        ViewModel.Index >= 0 && ViewModel.Index < ViewModel.Film.Count ? ViewModel.Film[ViewModel.Index] : null;

    private string FolderName()
    {
        var folder = Path.GetDirectoryName(CurrentFilmItem()?.Path ?? ViewModel.Film[0].Path) ?? "";
        var name = Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return string.IsNullOrEmpty(name) ? folder : name;   // a drive root has no name of its own
    }

    private void FocusGalleryCard(FilmItem? item)
    {
        if (item is not null && GalleryGrid.ContainerFromItem(item) is Control container)
            container.Focus(FocusState.Programmatic);
        else
            GalleryGrid.Focus(FocusState.Programmatic);
    }

    private IEnumerable<(SelectorItem Container, int Index)> RealizedGalleryCards()
    {
        if (GalleryGrid.ItemsPanelRoot is not { } panel)
            yield break;
        foreach (var child in panel.Children)
        {
            if (child is not SelectorItem container)
                continue;
            var index = GalleryGrid.IndexFromContainer(container);
            if (index >= 0)
                yield return (container, index);
        }
    }

    // ---------- Cards ----------

    private void Gallery_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        var item = (FilmItem)args.Item;
        if (args.InRecycleQueue)
        {
            MainViewModel.UnloadGalleryThumbnail(item);
            return;
        }
        if (_galleryOpen && args.ItemContainer is { } container)
            PrepareGalleryCard(container, args.ItemIndex);
    }

    private void PrepareGalleryCard(SelectorItem container, int index)
    {
        if (container.Content is not FilmItem item)
            return;
        item.GalleryWanted = true;
        _ = ViewModel.LoadGalleryThumbnailAsync(item, GalleryLayout.DecodeBox(_galleryLevel, DpiScale));
        if (_galleryRipple && container.ContentTemplateRoot is UIElement card)
            PlayEntrance(card, index);
    }

    /// <summary>One card's part in the ripple: it waits for its ring, then fades and grows into place. Runs on the compositor.</summary>
    private void PlayEntrance(UIElement card, int index)
    {
        var (width, height) = GalleryLayout.CardSize(_galleryLevel);
        var columns = GalleryLayout.Columns(Root.ActualWidth - GalleryPaddingX, width);
        var delay = TimeSpan.FromMilliseconds(GalleryLayout.RippleDelayMs(index, ViewModel.Index, columns));
        var duration = TimeSpan.FromMilliseconds(EntranceMs);

        var visual = ElementCompositionPreview.GetElementVisual(card);
        var compositor = visual.Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f));   // Fluent "decelerate"
        visual.CenterPoint = new Vector3((float)(width / 2 - GalleryCardMargin), (float)(height / 2 - GalleryCardMargin), 0);

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0, 0);
        fade.InsertKeyFrame(1, 1, easing);
        var grow = compositor.CreateVector3KeyFrameAnimation();
        grow.InsertKeyFrame(0, new Vector3(0.88f, 0.88f, 1));
        grow.InsertKeyFrame(1, Vector3.One, easing);
        foreach (KeyFrameAnimation animation in new KeyFrameAnimation[] { fade, grow })
        {
            animation.Duration = duration;
            animation.DelayTime = delay;
            animation.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;   // hidden while it waits its turn
        }
        visual.StartAnimation("Opacity", fade);
        visual.StartAnimation("Scale", grow);
    }

    // Hover: the picture lifts a little, less than in the strip because gallery cards are bigger.
    private void GalleryThumb_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        var face = (FrameworkElement)sender;
        face.CenterPoint = new Vector3((float)face.ActualWidth / 2, (float)face.ActualHeight / 2, 0);
        face.Scale = new Vector3(1.04f, 1.04f, 1);
        face.Translation = new Vector3(0, -3, 0);
    }

    // ---------- Opening an image ----------

    private async void Gallery_ItemClick(object sender, ItemClickEventArgs e) => await OpenFromGalleryAsync((FilmItem)e.ClickedItem);

    /// <summary>The picture grows out of its card into the full view while the grid fades away.</summary>
    private async Task OpenFromGalleryAsync(FilmItem item)
    {
        var isCurrent = ReferenceEquals(item, CurrentFilmItem());
        if (!isCurrent && GalleryGrid.ContainerFromItem(item) is SelectorItem { ContentTemplateRoot: Panel card }
            && card.Children.Count > 0 && card.Children[0] is FrameworkElement face)
            CaptureHero(face);   // the picture, not the name under it
        CloseGallery();
        if (!isCurrent)
            await ViewModel.GoToAsync(item);
    }

    // ---------- Size ----------

    private void ChangeGalleryLevel(int delta) => GallerySizeSlider.Value = GalleryLayout.ClampLevel(_galleryLevel + delta);

    private void GallerySize_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        var level = GalleryLayout.ClampLevel((int)Math.Round(e.NewValue));
        if (level == _galleryLevel)
            return;
        _galleryLevel = level;
        ApplyGallerySize();
        (Settings.Load() with { GallerySize = level }).Save();
    }

    private void ApplyGallerySize()
    {
        if (GalleryGrid.ItemsPanelRoot is not ItemsWrapGrid panel)
            return;
        var (width, height) = GalleryLayout.CardSize(_galleryLevel);
        panel.ItemWidth = width;
        panel.ItemHeight = height;
        if (!_galleryOpen)
            return;
        var box = GalleryLayout.DecodeBox(_galleryLevel, DpiScale);
        foreach (var (container, _) in RealizedGalleryCards())
        {
            if (container.Content is FilmItem item)
                _ = ViewModel.LoadGalleryThumbnailAsync(item, box);   // reloads only cards that grew past their decoded size
        }
    }

    private void Gallery_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (!IsDown(VirtualKey.Control))
            return;
        ChangeGalleryLevel(Math.Sign(e.GetCurrentPoint(GalleryGrid).Properties.MouseWheelDelta));
        e.Handled = true;
    }

    // ---------- Keyboard ----------

    /// <summary>
    /// Keys while the gallery is open. Arrows, Home/End and Page Up/Down are left to the grid, which moves focus between cards;
    /// everything that would change the photo behind it is ignored. Returns whether the key was used.
    /// </summary>
    private bool GalleryKey(VirtualKey key, bool ctrl)
    {
        switch (key)
        {
            case VirtualKey.Escape:
            case VirtualKey.G when !ctrl:
                CloseGallery();
                return true;
            case VirtualKey.Enter or VirtualKey.Space:
                if (FocusManager.GetFocusedElement(Root.XamlRoot) is SelectorItem { Content: FilmItem item })
                    _ = OpenFromGalleryAsync(item);
                return true;
            case VirtualKey.F1:
                ToggleShortcuts();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Layout-independent + / − resize the cards, like they zoom the photo outside the gallery.</summary>
    private bool GalleryCharacter(char c)
    {
        switch (c)
        {
            case '+' or '=': ChangeGalleryLevel(+1); return true;
            case '-': ChangeGalleryLevel(-1); return true;
            case '?': ToggleShortcuts(); return true;
            default: return false;
        }
    }

    private void Gallery_Click(object sender, RoutedEventArgs e) => ToggleGallery();
}
