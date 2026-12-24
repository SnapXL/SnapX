// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO.Abstractions;
using System.Runtime.InteropServices;

namespace SnapX.Build;

internal class Runfile(
    ILogger Logger,
    ICommandRunner CommandRunner,
    IFileSystem FileSystem,
    BuildConfig config
)
{
    private readonly required IFileSystem _fileSystem;

    public Runfile()
    {
        _fileSystem = new FileSystem();
    }

    internal async Task ProcessRunfile()
    {
        var targetInstallAssembly = config.TargetInstallAssembly;
        var edition = config.Edition;
        if (!config.ShouldSkip("tarball"))
        {
            config.SkippedStepsRaw = [.. config.SkippedStepsRaw, "archive"];
            config.SetSkippedSteps(config.SkippedStepsRaw);
            config.Tarballdir = config.Rundir;
            config.DestDir = config.Rundir;
            config.Prefix = string.Empty;
            // config.BinDir += Path.DirectorySeparatorChar;
            // config.LibDir = config.BinDir;
            // config.DisableWrapperScript = true;
            var tarballCreator = new Tarball(Logger, CommandRunner, FileSystem, config);
            await tarballCreator.ProcessAsync().ConfigureAwait(false);
        }
        var goBin = Environment.GetEnvironmentVariable("GOBIN");
        var goPath = Environment.GetEnvironmentVariable("GOPATH");
        var home =
            Environment.GetEnvironmentVariable("HOME")
            ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string selfextractPath;

        if (!string.IsNullOrEmpty(goBin))
        {
            selfextractPath = FileSystem.Path.Combine(goBin, "selfextract");
        }
        else if (!string.IsNullOrEmpty(goPath))
        {
            selfextractPath = FileSystem.Path.Combine(goPath, "bin", "selfextract");
        }
        else
        {
            selfextractPath = FileSystem.Path.Combine(home, "go", "bin", "selfextract");
        }

        if (!FileSystem.File.Exists(selfextractPath) || !IsExecutable(selfextractPath))
        {
            Logger.Information(
                $"selfextract not found or not executable at {selfextractPath}, installing..."
            );
            await InstallRunfile(CommandRunner, Logger).ConfigureAwait(false);
        }
        var fileTypeCheck = await CommandRunner
            .CaptureAsync("file", EscapeShellArg(selfextractPath))
            .ConfigureAwait(false);
        if (fileTypeCheck.Contains("dynamically linked", StringComparison.Ordinal))
        {
            Logger.Information(
                $"selfextract at {selfextractPath} is dynamically linked, reinstalling..."
            );
            await InstallRunfile(CommandRunner, Logger).ConfigureAwait(false);
        }
        var version = config.SnapXVersion;
        var arch = RuntimeInformation.ProcessArchitecture.ToString();
        var uname = OperatingSystem.IsFreeBSD() ? BuildConfig.Uname : string.Empty;
        var suffix = !string.IsNullOrEmpty(edition) ? $"-{edition}" : "";
        var unameSuffix = !string.IsNullOrEmpty(uname) ? $"-{uname}" : "";
        var runFileName = $"SnapX{suffix}-{config.Configuration}{unameSuffix}-{version}-{arch}.run";
        _fileSystem.File.Move(
            _fileSystem.Path.Join(config.BinDir, targetInstallAssembly ?? "snapx-ui"),
            _fileSystem.Path.Join(config.BinDir, "selfextract_startup"),
            true
        );
        await CommandRunner
            .RunAsync(selfextractPath, $"-v -f {runFileName} -C {config.Rundir} .")
            .ConfigureAwait(false);
    }

    async Task InstallRunfile(ICommandRunner commandRunner)
    {
        var installCmdArgs = new[]
        {
            "CGO_ENABLED=0",
            "go",
            "install",
            "-v",
            "github.com/synthesio/selfextract@latest",
        };

        await commandRunner.RunAsync("env", string.Join(' ', installCmdArgs)).ConfigureAwait(false);

        Logger.Information("selfextract installed/reinstalled successfully.");
    }

    static bool IsExecutable(string path)
    {
        try
        {
            return new FileInfo(path).Exists
                && (new FileInfo(path).Attributes & FileAttributes.Directory) == FileAttributes.None;
        }
        catch
        {
            return false;
        }
    }

    static string EscapeShellArg(string arg)
    {
        return "'" + arg.Replace("'", "'\"'\"'") + "'";
    }
}
