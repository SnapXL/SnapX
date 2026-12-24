// SPDX-License-Identifier: GPL-3.0-or-later

namespace Avalonia;

using Avalonia.Logging;

/// <summary>
/// Trim-friendly replacement for Avalonia.Desktop's platform detection.
/// Only backends for the target platform are compiled in.
/// </summary>
internal static class AppBuilderPlatformExtensions
{
    /// <param name="builder">The app builder to configure.</param>
    extension(AppBuilder builder)
    {
        /// <summary>
        /// Configures HarfBuzz, Skia and the windowing backend for the current OS.
        /// FreeBSD tries Wayland and falls back to X11.
        /// Linux gets X11 here; chain UseWaylandWithFallback() for Wayland.
        /// </summary>
        /// <returns>The same builder, for chaining.</returns>
        public AppBuilder UsePlatformDetect()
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
                    UseFreeBsdWayland(builder);
                }
#endif
                return builder;
            }
#endif

            Logger.TryGet(LogEventLevel.Warning, LogArea.Platform)?.Log(builder, messageTemplate: "No Avalonia platform backend was compiled in for this operating system");

            return builder;
        }
    }

#if FREEBSD
    /// <summary>
    /// Wraps the configured backend as a fallback in case Wayland fails to initialize.
    /// </summary>
    /// <param name="builder">A builder with the fallback backend already configured.</param>
    /// <exception cref="InvalidOperationException">A windowing backend is missing.</exception>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Any Wayland init failure should fall back.")]
    private static void UseFreeBsdWayland(AppBuilder builder)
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
            catch (Exception ex)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea.Platform)?.Log(null, "Unable to initialize the Wayland backend, falling back: {Error}", ex);
                fallback();
            }
        });
    }
#endif
}
