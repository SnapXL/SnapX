// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO.Abstractions;

namespace SnapX.Build;

internal class Uninstall(
    ILogger logger,
    IFileSystem fileSystem,
    BuildConfig config,
    IDirectoryService directoryService
)
{
    private static readonly string[] libraryExtensions = ["*.so", "*.dylib", "*.dll"];

    internal async Task ProcessUninstallAsync()
    {
        if (fileSystem.Directory.Exists(config.BinDir))
        {
            string[] searchPatterns =
            [
                "*snapx*",
                "libe_sqlite3.so",
                "libHarfBuzzSharp.so",
                "libSkiaSharp.so",
            ];

            await directoryService
                .TryDeleteMatchingFilesAsync(config.BinDir, searchPatterns)
                .ConfigureAwait(false);
            // Previously, SnapX pooped out *.so files in the LibDir without the snapx directory.
            await directoryService
                .TryDeleteMatchingFilesAsync(
                    fileSystem.Path.Combine(config.LibDir, ".."),
                    searchPatterns
                )
                .ConfigureAwait(false);
        }

        if (fileSystem.Directory.Exists(config.OutputDir))
        {
            foreach (var pattern in libraryExtensions)
            {
                foreach (
                    var file in fileSystem.Directory.GetFiles(
                        config.OutputDir,
                        pattern,
                        SearchOption.TopDirectoryOnly
                    )
                )
                {
                    var fileName = fileSystem.Path.GetFileName(file);
                    var installedPath = fileSystem.Path.Combine(config.BinDir, fileName);
                    await directoryService.TryDeleteFileAsync(installedPath).ConfigureAwait(false);
                }
            }
        }

        if (fileSystem.Directory.Exists(config.Applicationsdir))
        {
            foreach (
                var file in fileSystem.Directory.GetFiles(
                    config.Applicationsdir,
                    "sh.snapx.SnapX.desktop",
                    SearchOption.TopDirectoryOnly
                )
            )
            {
                await directoryService.TryDeleteFileAsync(file).ConfigureAwait(false);
            }
        }

        if (fileSystem.Directory.Exists(config.Metainfodir))
        {
            foreach (
                var file in fileSystem.Directory.GetFiles(
                    config.Metainfodir,
                    "sh.snapx.SnapX.metainfo.xml",
                    SearchOption.TopDirectoryOnly
                )
            )
            {
                await directoryService.TryDeleteFileAsync(file).ConfigureAwait(false);
            }
        }
        if (fileSystem.Directory.Exists(config.LibDir))
        {
            var libDir = fileSystem.Path.GetFullPath(config.LibDir);

            var forbiddenRoots = new[]
            {
                "/",
                "/usr",
                "/lib",
                "/lib64",
                "/usr/lib",
                "/usr/lib64",
                "/usr/local/lib",
                "/usr/lib/x86_64-linux-gnu",
                "/lib/x86_64-linux-gnu",
                "/usr/lib/i386-linux-gnu",
                "/lib/i386-linux-gnu",
                "/usr/lib/arm-linux-gnueabihf",
                "/lib/arm-linux-gnueabihf",
            };

            if (forbiddenRoots.Any(root => string.Equals(libDir, root, StringComparison.Ordinal)))
            {
                logger.Warning(
                    "Refusing to clean protected system library directory: {LibDir}",
                    libDir
                );
                return;
            }

            foreach (
                var file in fileSystem.Directory.GetFiles(libDir, "*", SearchOption.AllDirectories)
            )
            {
                await directoryService.TryDeleteFileAsync(file).ConfigureAwait(false);
            }
        }
        if (fileSystem.Directory.Exists(config.Icondir))
        {
            foreach (
                var file in fileSystem.Directory.GetFiles(
                    config.Icondir,
                    "*sh.snapx.SnapX*",
                    SearchOption.AllDirectories
                )
            )
            {
                await directoryService.TryDeleteFileAsync(file).ConfigureAwait(false);
            }
        }
        if (fileSystem.Directory.Exists(config.Docdir))
        {
            foreach (
                var file in fileSystem.Directory.GetFiles(
                    config.Docdir,
                    "*.md",
                    SearchOption.TopDirectoryOnly
                )
            )
            {
                await directoryService.TryDeleteFileAsync(file).ConfigureAwait(false);
            }
        }

        if (fileSystem.Directory.Exists(config.Licensedir))
        {
            foreach (
                var file in fileSystem.Directory.GetFiles(
                    config.Licensedir,
                    "LICENSE.md",
                    SearchOption.TopDirectoryOnly
                )
            )
            {
                await directoryService.TryDeleteFileAsync(file).ConfigureAwait(false);
            }
        }

        if (fileSystem.Directory.Exists(fileSystem.Path.Join(config.Datadir, "SnapX")))
        {
            foreach (
                var file in fileSystem.Directory.GetFiles(
                    fileSystem.Path.Join(config.Datadir, "SnapX"),
                    "*.json",
                    SearchOption.AllDirectories
                )
            )
            {
                await directoryService.TryDeleteFileAsync(file).ConfigureAwait(false);
            }
        }

        // Remove NMH binary
        if (config.NMHostPath is not null)
        {
            await directoryService.TryDeleteFileAsync(config.NMHostPath).ConfigureAwait(false);
        }

        // Clean up empty directories (optional, and cautious)
        await directoryService.TryDeleteEmptyDirAsync(config.BinDir).ConfigureAwait(false);
        await directoryService.TryDeleteEmptyDirAsync(config.Applicationsdir).ConfigureAwait(false);
        await directoryService.TryDeleteEmptyDirAsync(config.Metainfodir).ConfigureAwait(false);
        await directoryService.TryDeleteEmptyDirAsync(config.Docdir).ConfigureAwait(false);
        await directoryService.TryDeleteEmptyDirAsync(config.Licensedir).ConfigureAwait(false);
        await directoryService
            .TryDeleteEmptyDirAsync(fileSystem.Path.Join(config.Datadir, "SnapX"))
            .ConfigureAwait(false);
        await directoryService.TryDeleteEmptyDirAsync(config.LibDir).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(config.DestDir))
        {
            await directoryService.TryDeleteEmptyDirAsync(config.DestDir).ConfigureAwait(false);
        }
    }
}
