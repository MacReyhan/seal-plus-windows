using System.Diagnostics;
using System.IO;

namespace SealPlus.Services;

/// <summary>Minimal file logger so crashes on a user machine leave a trail.</summary>
public static class AppLog
{
    private static readonly object Sync = new();
    private static readonly string LogDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SealPlus", "logs");

    public static string LogPath => Path.Combine(LogDirectory, "app.log");

    public static void Write(string message, Exception? ex = null)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var line = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] {message}";
            if (ex is not null) line += Environment.NewLine + ex;
            lock (Sync) File.AppendAllText(LogPath, line + Environment.NewLine);
        }
        catch
        {
            // Logging must never take the app down.
        }
    }

    public static void OpenLogFolder()
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            Process.Start(new ProcessStartInfo("explorer.exe", LogDirectory) { UseShellExecute = true });
        }
        catch { }
    }
}
