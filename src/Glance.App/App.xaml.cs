using System.Text.RegularExpressions;
using Glance.Core;
using Glance.Imaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Windows.ApplicationModel.Activation;

namespace Glance.App;

public partial class App : Application
{
    // ponytail: plain DI container, no Generic Host — Host startup cost hurts the cold-start budget.
    public static IServiceProvider Services { get; } = new ServiceCollection()
        .AddSingleton<WicDecoder>()
        .AddSingleton<IImageDecoder>(s => s.GetRequiredService<WicDecoder>())
        .AddSingleton<IImageDecoder, PdfDecoder>()
        .AddSingleton<IImageDecoder, EpsPreviewDecoder>()
        .AddSingleton<IImageDecoder, RawPreviewDecoder>()
        .AddSingleton<IImageDecoder, MagickDecoder>()   // registering doesn't load Magick
        .AddSingleton<DecoderRouter>()
        .AddSingleton<ImageLoader>()
        .AddSingleton<MainViewModel>()
        .BuildServiceProvider();

    private readonly AppActivationArguments _activation;
    private MainWindow? _window;

    public App(AppActivationArguments activation, AppInstance instance)
    {
        _activation = activation;
        InitializeComponent();

        UnhandledException += (_, e) => Log.Error("Unhandled exception", e.Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => Log.Error("Unobserved task exception", e.Exception);

        instance.Activated += (_, args) => _window?.DispatcherQueue.TryEnqueue(async () =>
        {
            _window.BringToFront();
            if (FileFrom(args) is { } path)
                await ViewModel.OpenAsync(path);
        });
    }

    private static MainViewModel ViewModel => Services.GetRequiredService<MainViewModel>();

    protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        string? path;
        try
        {
            path = FileFrom(_activation);
            // Explorer starts us in the photo's folder. Leave it before anything loads: ImageMagick reads configuration from the
            // working directory and Windows searches it for programs and DLLs, so a folder of downloads could plant either.
            // It also keeps that folder locked against renaming and deleting for as long as Glance runs.
            Environment.CurrentDirectory = AppContext.BaseDirectory;
            _window = new MainWindow(ViewModel);
            _window.Activate();
        }
        catch (Exception ex)
        {
            // Without a window this process would live on unseen, keep the instance key and swallow every later launch.
            Log.Error("Startup failed", ex);
            Environment.Exit(1);
            return;
        }

        if (path is not null)
            await ViewModel.OpenAsync(path);

        if (!Settings.Load().FirstRunDone)
        {
            try
            {
                await _window.ShowOnboardingAsync();
                (Settings.Load() with { FirstRunDone = true }).Save();   // only once it was actually shown
            }
            catch (Exception ex)
            {
                Log.Error("Onboarding failed", ex);   // never worth crashing the viewer over
            }
        }
    }

    /// <summary>File from a file-association activation, or from the command line of a plain launch.</summary>
    private static string? FileFrom(AppActivationArguments args) => args.Data switch
    {
        IFileActivatedEventArgs file => file.Files.FirstOrDefault()?.Path,
        ILaunchActivatedEventArgs launch => FirstExistingPath(launch.Arguments),
        _ => null,
    };

    // Arguments may or may not start with the exe; take the first token that is an existing file or folder.
    private static string? FirstExistingPath(string? commandLine) =>
        commandLine is null ? null
        : Regex.Matches(commandLine, "\"([^\"]*)\"|(\\S+)")
            .Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value)
            .Where(t => !t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && (File.Exists(t) || Directory.Exists(t)))
            .Select(Path.GetFullPath)   // the working directory changes right after this
            .FirstOrDefault();
}
