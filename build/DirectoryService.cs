// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO.Abstractions;

namespace SnapX.Build;

internal class DirectoryService(
    ILogger logger,
    IFileSystem fileSystem,
    IFileInstallService fileInstallService
) : IDirectoryService
{
    private const string DefaultMarkerFileName = "build.sh";
    public async Task TryDeleteJsonFilesInDirectoryAsync(string directoryPath)
    {
        if (fileSystem.Directory.Exists(directoryPath))
        {
            foreach (
                var file in fileSystem.Directory.GetFiles(
                    directoryPath,
                    "*.json",
                    SearchOption.TopDirectoryOnly
                )
            )
            {
                await TryDeleteFileAsync(file).ConfigureAwait(false);
            }
        }
    }

    public async Task TryDeleteFileAsync(string path)
    {
        if (!fileSystem.File.Exists(path))
        {
            return;
        }

        await fileInstallService.RunInstallCommandAsync($"-f {path}", "rm").ConfigureAwait(false);
        logger.Information("Removed file: {Path}", path);
    }

    public async Task TryDeleteEmptyDirAsync(string path)
    {
        if (
            !fileSystem.Directory.Exists(path)
            || fileSystem.Directory.EnumerateFileSystemEntries(path).Any()
        )
        {
            return;
        }

        await fileInstallService.RunInstallCommandAsync(path, "rmdir").ConfigureAwait(false);
        logger.Information("Removed empty directory: {Path}", path);
    }

    public async Task TryDeleteMatchingFilesAsync(string directoryPath, string[] searchPatterns)
    {
        if (!fileSystem.Directory.Exists(directoryPath))
        {
            return;
        }

        var filesToDelete = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var pattern in searchPatterns)
        {
            foreach (
                var file in fileSystem.Directory.GetFiles(
                    directoryPath,
                    pattern,
                    SearchOption.TopDirectoryOnly
                )
            )
            {
                filesToDelete.Add(file);
            }
        }

        foreach (var file in filesToDelete)
        {
            await TryDeleteFileAsync(file).ConfigureAwait(false);
        }
    }

    public async Task EnsureDirectoryExistsAsync(string directory)
    {
        if (fileSystem.Directory.Exists(directory))
        {
            return;
        }

        try
        {
            // This might require elevation if it's a protected path.
            _ = fileSystem.Directory.CreateDirectory(directory);
            logger.Information("Successfully created directory: {Directory}", directory);
        }
        catch (UnauthorizedAccessException)
        {
            logger.Warning(
                "Failed to create directory '{Directory}' due to permissions. Attempting with install command.",
                directory
            );
            // Fallback to RunInstallCommand which might use sudo
            await fileInstallService
                .RunInstallCommandAsync($"-p \"{directory}\"", "mkdir")
                .ConfigureAwait(false);
        }
    }

    public string FindRoot(string? startPath = null, string? markerFileName = null)
    {
        if (startPath is null)
        {
            startPath = fileSystem.Directory.GetCurrentDirectory();
        }
        else if (!fileSystem.Directory.Exists(startPath))
        {
            throw new DirectoryNotFoundException($"Start path '{startPath}' does not exist.");
        }
        markerFileName ??= DefaultMarkerFileName;
        var dir = fileSystem.DirectoryInfo.New(path: startPath);

        while (dir != null)
        {
            var buildScript = fileSystem.Path.Combine(dir.FullName, markerFileName);
            if (fileSystem.File.Exists(buildScript))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(
            $"Could not locate root directory (no {markerFileName} found in any parent directory)."
        );
    }
}
