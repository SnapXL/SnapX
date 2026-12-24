// SPDX-License-Identifier: GPL-3.0-or-later

namespace SnapX.Build;

/// <summary>
/// Defines an abstraction for executing external processes and system commands.
/// </summary>
internal interface ICommandRunner
{
    /// <summary>
    /// Executes an external command asynchronously without capturing its output.
    /// </summary>
    /// <param name="command">The binary or script to execute (e.g., "chmod").</param>
    /// <param name="args">The command-line arguments to pass.</param>
    /// <returns>A task representing the completion of the command.</returns>
    Task RunAsync(string command, string args);

    /// <summary>
    /// Executes a command and returns its standard output as a string.
    /// </summary>
    /// <param name="command">The binary or script to execute (e.g., "arch").</param>
    /// <param name="args">The command-line arguments to pass.</param>
    /// <returns>The trimmed standard output of the command.</returns>
    Task<string> CaptureAsync(string command, string args);
}
