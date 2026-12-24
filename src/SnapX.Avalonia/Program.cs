namespace SnapX;

using Avalonia;

internal static class Program
{
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if LINUX
            .UseWaylandWithFallback()
#endif
            .LogToTrace();
}
