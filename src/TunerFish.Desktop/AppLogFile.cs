using Serilog;
using TunerFish.Services;

namespace TunerFish;

/// <summary>
/// Writes the app's log (<see cref="AppLog"/>) to daily files in <see cref="AppPaths.LogDir"/>, a month of them.
/// Each line is written straight away, so a crash can't lose it; several running copies can share a file.
/// </summary>
internal static class AppLogFile
{
    public static string Directory => AppPaths.Current.LogDir;

    public static void Start()
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.File(Path.Combine(Directory, "tunerfish-.log"), rollingInterval: RollingInterval.Day,
                          retainedFileCountLimit: 31, shared: true,
                          outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss}  {Area,-9:l} {Message:l}{NewLine}")
            .CreateLogger();
    }

    /// <summary>Never fails: a log mustn't break the app.</summary>
    public static void Write(LogArea area, string message)
    {
        try { Log.ForContext("Area", area.ToString()).Information("{Text}", AppLog.Clean(message)); }
        catch { /* nowhere to say so */ }
    }

    public static void Stop() => Log.CloseAndFlush();

    /// <summary>The newest lines of the log (across the daily files), oldest first; empty if there's none.</summary>
    public static string NewestText(int lines = 1000)
    {
        var all = new List<string>();
        try
        {
            // Daily files are named tunerfish-yyyyMMdd.log, so their names sort by date.
            foreach (var file in System.IO.Directory.GetFiles(Directory, "tunerfish-*.log").Order(StringComparer.Ordinal))
            {
                // Shared, as Serilog writes it with shared: true.
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                while (reader.ReadLine() is { } line) all.Add(line);
            }
        }
        catch (Exception) { } // no folder yet, or a file gone: what was read is still worth showing
        return AppLog.Newest(all, lines);
    }
}
