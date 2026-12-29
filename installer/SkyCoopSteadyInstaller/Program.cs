using Avalonia;
using System;
using System.Threading.Tasks;

namespace SkyCoopInstaller;

class Program
{
    public static MainWindow mainWindow;
    [STAThread]
    public static void Main(string[] args)
    {
        if (Array.Exists(args, arg => arg.Equals("-silent", StringComparison.OrdinalIgnoreCase)))
        {
            RunSilentSetup().GetAwaiter().GetResult();
            return;
        }
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    private static async Task RunSilentSetup()
    {
        Downloader.SilentMode = true;
        await FileManager.FetchInstallerData();
        AutoSetup.Begin();
        while (AutoSetup.Installing)
            await Task.Delay(500);
        Environment.Exit(AutoSetup.Failed ? 1 : 0);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
