// SPDX-License-Identifier: GPL-3.0-or-later

using Avalonia;

namespace SnapX.Avalonia;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        StartupMetrics.Log("Program started");

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if WINDOWS
            .With(new Win32PlatformOptions
            {
                OverlayPopups = true,
            })
#endif
#if MACOS
            .With(new AvaloniaNativePlatformOptions
            {
                RenderingMode = [AvaloniaNativeRenderingMode.Metal, AvaloniaNativeRenderingMode.OpenGl, AvaloniaNativeRenderingMode.Software],
                OverlayPopups = true,
            })
#endif
#if LINUX || FREEBSD
            .With(new X11PlatformOptions
            {
                RenderingMode = [X11RenderingMode.Egl, X11RenderingMode.Glx, X11RenderingMode.Software],
                OverlayPopups = true,
#if FREEBSD
                UseGLibMainLoop = true,
#endif
            })
#endif
#if LINUX || FREEBSD
            .With(new WaylandPlatformOptions
            {
                AppId = "sh.snapx.SnapX",
                UseDmabufSwapchain = true,
                UsePartialPresentation = true,
#if FREEBSD
                UseGLibMainLoop = true,
#endif
            })
#endif
#if LINUX
            .UseWaylandWithFallback()
#endif
            .LogToTextWriter(Console.Out, global::Avalonia.Logging.LogEventLevel.Warning);
}
