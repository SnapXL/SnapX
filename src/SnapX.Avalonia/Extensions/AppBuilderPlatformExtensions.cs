namespace Avalonia;

using Avalonia.Logging;

#pragma warning disable SA1600 // Elements should be documented
internal static class AppBuilderPlatformExtensions
#pragma warning restore SA1600 // Elements should be documented
{
    extension(AppBuilder builder)
    {
#pragma warning disable SA1600 // Elements should be documented
        public AppBuilder UsePlatformDetect()
#pragma warning restore SA1600 // Elements should be documented
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.UseHarfBuzz();

#if WINDOWS
            if (OperatingSystem.IsWindows())
            {
                builder.UseWin32();
                builder.UseSkia();
                return builder;
            }
#endif

#if MACOS
            if (OperatingSystem.IsMacOS())
            {
                builder.UseAvaloniaNative();
                builder.UseSkia();
                return builder;
            }
#endif

#if LINUX || FREEBSD
            if (OperatingSystem.IsLinux() || OperatingSystem.IsFreeBSD())
            {
                builder.UseX11();
                builder.UseSkia();
#if FREEBSD
                if (OperatingSystem.IsFreeBSD())
                {
                    UseWaylandWithFallback(builder);
                }
#endif
                return builder;
            }
#endif

            Logger.TryGet(LogEventLevel.Warning, area: "Platform")?.Log(builder, messageTemplate: "No Avalonia platform backend was compiled in for this operating system");

            return builder;
        }
    }

#if FREEBSD
    private static void UseWaylandWithFallback(AppBuilder builder)
    {
        var fallback = builder.WindowingSubsystemInitializer
            ?? throw new InvalidOperationException("A fallback windowing backend must be configured before enabling Wayland.");

        builder.UseWayland();

        var wayland = builder.WindowingSubsystemInitializer
            ?? throw new InvalidOperationException("UseWayland did not configure a windowing backend.");

        builder.UseWindowingSubsystem(() =>
        {
            try
            {
                wayland();
            }
#pragma warning disable CA1031 // Do not catch general exception types
            catch (Exception ex)
#pragma warning restore CA1031 // Do not catch general exception types
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea.Platform)?.Log(null, "Unable to initialize the Wayland backend, falling back: {Error}", ex);
                fallback();
            }
        });
    }
#endif
}
