using System.Diagnostics;
using Avalonia;

namespace MangaReader.Presentation.Avalonia;

internal static class Program
{
    private static readonly Stopwatch StartupStopwatch = Stopwatch.StartNew();

    public static long ElapsedMs => StartupStopwatch.ElapsedMilliseconds;

    [STAThread]
    public static void Main(string[] args)
    {
        Console.WriteLine($"[0ms] [Program] Main START, ProcessId: {Environment.ProcessId}");
        Console.WriteLine($"[0ms] [Program] Args: {string.Join(", ", args)}");

        // Pass file path from command line if provided
        if (args.Length > 0)
        {
            var filePath = args[0];
            // Handle quoted paths (e.g., "C:\path\file.cbz")
            if (filePath.StartsWith('"') && filePath.EndsWith('"'))
            {
                filePath = filePath[1..^1];
            }
            App.SetPendingFilePath(filePath);
        }

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);

        Console.WriteLine($"[{ElapsedMs}ms] [Program] Main END");
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder
            .Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}