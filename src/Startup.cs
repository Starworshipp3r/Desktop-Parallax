using System;
using Microsoft.Win32;

namespace Parallax;

internal static class Startup
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "Desktop Parallax";
    static string Command => $"\"{Environment.ProcessPath}\"";

    public static bool Enabled => string.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\" + Key, Name, null) as string,
        Command, StringComparison.OrdinalIgnoreCase);

    public static void Set(bool enabled)
    {
        if (Enabled == enabled) return;
        using var run = Registry.CurrentUser.CreateSubKey(Key);
        if (enabled)
        {
            if (run.GetValue(Name) != null) throw new InvalidOperationException("A different startup entry already uses this name.");
            run.SetValue(Name, Command);
        }
        else run.DeleteValue(Name, false);
    }
}
