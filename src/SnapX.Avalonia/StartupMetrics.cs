using System.Diagnostics;

namespace SnapX.Avalonia;

internal static class StartupMetrics
{
    public static readonly long StartTimestamp = Stopwatch.GetTimestamp();

    public static void Log(string milestone)
    {
        var elapsed = Stopwatch.GetElapsedTime(StartTimestamp);
        Console.WriteLine($"[Startup] {milestone}: {elapsed.TotalMilliseconds:F2} ms");
    }
}
