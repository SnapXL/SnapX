// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO.Abstractions;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SnapX.Build;

#pragma warning disable MA0049 // Type name should not match containing namespace
internal class Build(
#pragma warning restore MA0049 // Type name should not match containing namespace
    ILogger logger,
    ICommandRunner commandRunner,
    IFileSystem fileSystem,
    BuildConfig config
)
{
    private bool HasLoggedInfo;

    internal async Task ProcessBuildProjectAsync(string project)
    {
        LogBuildInfo();

        var index = Array.IndexOf(config.ProjectsToBuild, project);
        var assemblyName = config.KnownAssemblyNames[index];
        var ridPart = $"-r {config.Runtime}";
        var arch = RuntimeInformation.OSArchitecture.ToString().ToUpperInvariant();
        var isUnsupportedArch = arch is "S390X" or "PPC64LE";
        var ridArg = OperatingSystem.IsLinux() && !isUnsupportedArch ? "" : ridPart;

        await commandRunner
            .RunAsync(
                "dotnet",
                $"publish \"{project}\" --configuration {config.Configuration} --nologo -o \"{fileSystem.Path.Combine(config.OutputDir, assemblyName)}\" {ridArg} {config.ExtraArgs}"
            )
            .ConfigureAwait(false);

        if (project.Contains("NativeMessagingHost", StringComparison.OrdinalIgnoreCase))
        {
            await HandleNativeMessagingHostAsync(
                    assemblyName,
                    config.OutputDir,
                    config.LibDir,
                    config.ProjectsToBuild.Where(p =>
                        !p.Contains("NativeMessagingHost", StringComparison.OrdinalIgnoreCase)
                    )
                )
                .ConfigureAwait(false);
        }
    }

    private void LogBuildInfo()
    {
        if (HasLoggedInfo)
        {
            return;
        }

        logger.Information("Operating System: {OSDescription}", RuntimeInformation.OSDescription);
        logger.Information("SnapX Version: {SnapXVersion}", config.SnapXVersion);
        logger.Information("Architecture: {OSArchitecture}", RuntimeInformation.OSArchitecture);
        logger.Information("Runtime Identifier: {RuntimeIdentifier}", RuntimeInformation.RuntimeIdentifier);
        HasLoggedInfo = true;
    }

    private async Task HandleNativeMessagingHostAsync(
        string assemblyName,
        string outputDir,
        string libDir,
        IEnumerable<string> otherProjects
    )
    {
        var finalAssemblyName = assemblyName;
        if (OperatingSystem.IsWindows())
        {
            finalAssemblyName += ".exe";
        }

        var sourceNMHOutputPath = fileSystem.Path.Combine(
            outputDir,
            assemblyName,
            finalAssemblyName
        );

        foreach (var builtProject in otherProjects)
        {
            var builtAssemblyName = config.KnownAssemblyNames[
                Array.IndexOf(config.ProjectsToBuild, builtProject)
            ];
            fileSystem.File.Copy(
                sourceNMHOutputPath,
                fileSystem.Path.Combine(outputDir, builtAssemblyName, finalAssemblyName),
                overwrite: true
            );
        }

        fileSystem.Directory.Delete(
            fileSystem.Path.Combine(outputDir, assemblyName),
            recursive: true
        );

        var manifestFiles = fileSystem.Directory.GetFiles(
            outputDir,
            "host-manifest-*.json",
            SearchOption.AllDirectories
        );
        await SyncManifestBinaryPathsAsync(assemblyName, libDir, manifestFiles)
            .ConfigureAwait(false);
    }

    private async Task SyncManifestBinaryPathsAsync(
        string assemblyName,
        string libDir,
        string[] manifestFiles
    )
    {
        foreach (var manifestFile in manifestFiles)
        {
            var json = JsonNode
                .Parse(await fileSystem.File.ReadAllTextAsync(manifestFile).ConfigureAwait(false))
                ?.AsObject();
            var nMHostPath = !OperatingSystem.IsWindows()
                ? fileSystem.Path.Join(libDir, "snapx", assemblyName)
                : null;

            if (string.IsNullOrWhiteSpace(nMHostPath))
            {
                logger.Information("Skipping {ManifestFile} since NMHostPath was not provided", manifestFile);
                continue;
            }
            if (json is null)
            {
                continue;
            }

            json["path"] = nMHostPath;

            await fileSystem
                .File.WriteAllTextAsync(
                    manifestFile,
                    json.ToJsonString(
                        new JsonSerializerOptions
                        {
                            WriteIndented = true,
                            Encoder = System
                                .Text
                                .Encodings
                                .Web
                                .JavaScriptEncoder
                                .UnsafeRelaxedJsonEscaping,
                        }
                    )
                )
                .ConfigureAwait(false);
        }
    }
}
