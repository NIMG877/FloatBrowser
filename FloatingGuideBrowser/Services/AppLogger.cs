using System.Diagnostics;

namespace FloatingGuideBrowser.Services;

public static class AppLogger
{
    private static readonly object Sync = new();
    private static StreamWriter? _writer;

    public static void Log(string message)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} {message}";
        Debug.WriteLine(line);

        lock (Sync)
        {
            try
            {
                if (_writer is null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(AppPaths.LogPath)!);
                    _writer = new StreamWriter(AppPaths.LogPath, append: true) { AutoFlush = true };
                }

                _writer.WriteLine(line);
            }
            catch
            {
                // Logging must never take down the application; drop the writer so the next
                // call retries opening the file.
                _writer = null;
            }
        }
    }
}
