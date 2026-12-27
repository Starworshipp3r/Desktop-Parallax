using System;
using System.Runtime.InteropServices;

namespace Parallax;

[StructLayout(LayoutKind.Sequential)]
internal struct RectI { public int Left, Top, Right, Bottom; }
[StructLayout(LayoutKind.Sequential)]
internal struct Pixel { public int X, Y; }

internal static class Native
{
    [DllImport("user32", CharSet = CharSet.Unicode)] internal static extern bool SetWindowText(nint w, string text);
    [DllImport("user32")] internal static extern nint GetShellWindow();
    [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(nint w, out uint pid);
    [DllImport("user32", CharSet = CharSet.Unicode)] internal static extern nint FindWindowEx(nint parent, nint after, string? cls, string? title = null);
    [DllImport("user32")] internal static extern bool GetClientRect(nint w, out RectI r);
    [DllImport("user32")] internal static extern bool ScreenToClient(nint w, ref Pixel p);
    [DllImport("user32")] internal static extern bool GetCursorPos(out Pixel p);
    [DllImport("user32")] internal static extern nint WindowFromPoint(Pixel p);
    [DllImport("user32")] internal static extern nint GetAncestor(nint w, uint mode);
    [DllImport("user32")] internal static extern nint GetParent(nint w);
    [DllImport("user32")] internal static extern bool IsWindowVisible(nint w);
    [DllImport("user32")] internal static extern int GetSystemMetrics(int index);
    [DllImport("user32")] internal static extern bool ShowWindow(nint w, int cmd);
    [DllImport("user32")] internal static extern nint SendMessageTimeout(nint w, uint msg, nint wp, nint lp, uint flags, uint timeout, out nint result);
}

internal readonly record struct Desktop(nint Icons, nint Host, int X, int Y, int Width, int Height)
{
    static bool Owned(nint w, uint explorer)
    {
        Native.GetWindowThreadProcessId(w, out uint pid);
        return pid == explorer && Native.IsWindowVisible(w);
    }

    public static Desktop? Find(bool request = false)
    {
        var progman = Native.GetShellWindow();
        if (progman == 0 || progman != Native.FindWindowEx(0, 0, "Progman")) return null;
        Native.GetWindowThreadProcessId(progman, out uint pid);
        int width = Native.GetSystemMetrics(0), height = Native.GetSystemMetrics(1);
        for (nint icons = progman; icons != 0; icons = Native.FindWindowEx(0, icons == progman ? 0 : icons, "WorkerW"))
        {
            if (!Owned(icons, pid) || Native.FindWindowEx(icons, 0, "SHELLDLL_DefView") == 0) continue;
            for (nint host = icons; (host = Native.FindWindowEx(0, host, "WorkerW")) != 0;)
            {
                Pixel origin = default;
                if (Owned(host, pid) && Native.FindWindowEx(host, 0, "SHELLDLL_DefView") == 0 &&
                    Native.GetClientRect(host, out var area) && Native.ScreenToClient(host, ref origin) &&
                    origin.X >= 0 && origin.Y >= 0 && origin.X + width <= area.Right && origin.Y + height <= area.Bottom)
                    return new(icons, host, origin.X, origin.Y, width, height);
            }
        }
        if (!request) return null;
        // Ask Explorer for its wallpaper layer only when no suitable sibling exists.
        Native.SendMessageTimeout(progman, 0x052C, 0, 0, 2, 500, out _);
        return Find();
    }

    public bool Cursor(out Pixel p) => Native.GetCursorPos(out p) && (uint)p.X < Width && (uint)p.Y < Height &&
        Native.GetAncestor(Native.WindowFromPoint(p), 2) == Icons;
}
