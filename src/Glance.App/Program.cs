using System.Runtime.InteropServices;
using Glance.Core;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace Glance.App;

/// <summary>Single instance: a second launch hands its file to the running window and exits before any UI loads.</summary>
public static partial class Program
{
    private const string InstanceKey = "Glance.Main";

    [STAThread]
    private static int Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();

        // Installer hooks (per-user, no UI): Setup runs --register, Uninstall runs --unregister.
        var args = Environment.GetCommandLineArgs();
        if (args.Contains("--register"))
            return Registration.Register();
        if (args.Contains("--unregister"))
            return Registration.Unregister();

        var activation = AppInstance.GetCurrent().GetActivatedEventArgs();
        var main = AppInstance.FindOrRegisterForKey(InstanceKey);

        if (!main.IsCurrent)
        {
            AllowSetForegroundWindow(main.ProcessId);   // let the running instance come to the front
            // Off the STA thread; .NET's STA wait keeps pumping COM while we block.
            Task.Run(() => main.RedirectActivationToAsync(activation).AsTask()).Wait();
            return 0;
        }

        Settings.MigrateLegacyData();
        CleanAppTemp();

        try
        {
            Application.Start(p =>
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
                _ = new App(activation, main);
            });
        }
        finally
        {
            CleanAppTemp();
            PastedImages.DeleteOld(PastedImages.Folder, DateTime.UtcNow);   // on exit, so never the image being opened
        }
        return 0;
    }

    private static void CleanAppTemp()
    {
        var host = Path.GetFileNameWithoutExtension(Environment.ProcessPath);
        if (string.IsNullOrWhiteSpace(host))
            return;
        var tempRoot = Path.Combine(Settings.DataFolder, "temp");
        var dir = Path.Combine(tempRoot, host);
        try
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
            if (Directory.Exists(tempRoot) && !Directory.EnumerateFileSystemEntries(tempRoot).Any())
                Directory.Delete(tempRoot, recursive: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort; never block startup or shutdown.
        }
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(uint processId);
}
