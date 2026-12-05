using System;
using System.Diagnostics;
using System.IO;

namespace Maqloub.Services;

/// <summary>
/// Writes Maqloub's Trace messages to %LOCALAPPDATA%\Maqloub\logs\maqloub.log, so users can send it
/// when something goes wrong. It never contains the text the user converts.
/// The file is kept small: past 512 KB it moves to maqloub.old.log and a new one starts.
/// </summary>
public static class LogFile
{
    private const long MaxBytes = 512 * 1024;

    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Maqloub", "logs");

    public static string FilePath { get; } = Path.Combine(Folder, "maqloub.log");

    public static void Start()
    {
        try
        {
            Directory.CreateDirectory(Folder);

            if (File.Exists(FilePath) && new FileInfo(FilePath).Length > MaxBytes)
                File.Move(FilePath, Path.Combine(Folder, "maqloub.old.log"), overwrite: true);

            var writer = new StreamWriter(new FileStream(FilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite));
            Trace.Listeners.Add(new TimestampedListener(writer));
            Trace.AutoFlush = true;

            var version = typeof(LogFile).Assembly.GetName().Version;
            Trace.WriteLine($"---- Maqloub {version} started ({(StartupService.IsPackaged ? "Store" : "desktop")} build, Windows {Environment.OSVersion.Version}) ----");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Logging must never stop the app from starting.
        }
    }

    private sealed class TimestampedListener(TextWriter writer) : TextWriterTraceListener(writer)
    {
        public override void WriteLine(string? message) => base.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}");
    }
}
