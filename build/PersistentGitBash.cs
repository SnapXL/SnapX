// SPDX-License-Identifier: GPL-3.0-or-later

using System.Diagnostics;
using System.Text;

namespace SnapX.Build;

// For Windows only.
// The packaging logic has a hard dependency on the UNIX* Coreutils

internal sealed class PersistentGitBash : IDisposable
{
    private Process? BashProcess;
    private readonly StringBuilder OutputBuffer = new();
    private readonly StringBuilder ErrorBuffer = new();
    private TaskCompletionSource<(bool Success, string Output, string Error)>? CommandCompletion;
    private readonly Lock OmegaLock = new();

    internal PersistentGitBash(string bashPath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = bashPath,
            Arguments = "--noprofile --norc",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        BashProcess =
            Process.Start(psi) ?? throw new DllNotFoundException("Failed to start bash.exe");

        BashProcess.OutputDataReceived += OnOutputDataReceived;
        BashProcess.ErrorDataReceived += OnErrorDataReceived;
        BashProcess.BeginOutputReadLine();
        BashProcess.BeginErrorReadLine();
    }

    private void OnOutputDataReceived(object? sender, DataReceivedEventArgs e)
    {
        if (e.Data == null)
        {
            return;
        }

        lock (OmegaLock)
        {
            OutputBuffer.AppendLine(e.Data);

            if (!e.Data.Contains("__CMD_DONE__", StringComparison.Ordinal))
            {
                return;
            }

            var success = e.Data.EndsWith('0');
            var output = OutputBuffer.ToString();
            var error = ErrorBuffer.ToString();
            OutputBuffer.Clear();
            ErrorBuffer.Clear();

            _ = (CommandCompletion?.TrySetResult((success, output, error)));
        }
    }

    private void OnErrorDataReceived(object? sender, DataReceivedEventArgs e)
    {
        if (e.Data == null)
        {
            return;
        }

        lock (OmegaLock)
        {
            ErrorBuffer.AppendLine(e.Data);
        }
    }

    internal async Task<(bool Success, string Output, string Error)> RunCommandAsync(string command)
    {
        if (BashProcess == null || BashProcess.HasExited)
        {
            throw new InvalidOperationException(
                "Bash process is not running, did you install Git for Windows? Is it in your PATH?"
            );
        }

        lock (OmegaLock)
        {
            CommandCompletion = new TaskCompletionSource<(bool, string, string)>();
            OutputBuffer.Clear();
            ErrorBuffer.Clear();
        }

        var wrappedCommand = $"{command}; printf \"\\n__CMD_DONE__$?\\n\"";

        await BashProcess.StandardInput.WriteLineAsync(wrappedCommand).ConfigureAwait(false);
        await BashProcess.StandardInput.FlushAsync().ConfigureAwait(false);

        return await CommandCompletion.Task.ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (BashProcess == null)
        {
            return;
        }
#pragma warning disable CA1031 // Do not catch general exception types
        try
        {
            BashProcess.StandardInput.WriteLine("exit");
            BashProcess.StandardInput.Flush();
            _ = BashProcess.WaitForExit(2000);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error while exiting PersistentGitBash: {ex}");
        }
#pragma warning restore CA1031 // Do not catch general exception types
        BashProcess.Dispose();
        BashProcess = null;
    }
}
