using System;
using System.IO;

namespace Parallax;

internal static class Log
{
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Desktop Parallax");
    static long lastError = -60000;
    public static void Error(Exception error)
    {
        long now = Environment.TickCount64;
        if (now - lastError < 60000) return;
        lastError = now;
        try
        {
            Directory.CreateDirectory(Folder);
            var file = new FileInfo(Path.Combine(Folder, "diagnostics.log"));
            if (file.Exists && file.Length > 128 * 1024) file.MoveTo(file.FullName + ".old", true);
            File.AppendAllText(file.FullName, $"{DateTime.Now:u} {error}\n");
        }
        catch (Exception) { }
    }
}
