using System;
using System.Runtime.InteropServices;

namespace Parallax;

internal static class Coverage
{
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern nint GetTopWindow(nint parent);
    [DllImport("user32")] static extern nint GetWindow(nint w, uint cmd);
    [DllImport("user32")] static extern bool IsIconic(nint w);
    [DllImport("user32")] static extern int GetWindowLong(nint w, int index);
    [DllImport("user32")] static extern bool GetWindowRect(nint w, out RectI r);
    [DllImport("user32")] static extern bool SystemParametersInfo(uint action, uint param, out RectI area, uint flags);
    [DllImport("dwmapi", EntryPoint = "DwmGetWindowAttribute")] static extern int Cloaked(nint w, int attr, out int value, int size);
    [DllImport("dwmapi", EntryPoint = "DwmGetWindowAttribute")] static extern int Bounds(nint w, int attr, out RectI r, int size);
    [DllImport("gdi32")] static extern nint CreateRectRgn(int x, int y, int right, int bottom);
    [DllImport("gdi32")] static extern bool SetRectRgn(nint region, int x, int y, int right, int bottom);
    [DllImport("gdi32")] static extern int CombineRgn(nint dest, nint src, nint other, int op);
    [DllImport("gdi32")] static extern bool DeleteObject(nint obj);

    public static bool Fullscreen(Desktop d)
    {
        nint w = GetForegroundWindow();
        return w != 0 && w != d.Icons && w != d.Host && w != Native.GetShellWindow() &&
            !IsIconic(w) && GetWindowRect(w, out var r) && r.Left <= 0 && r.Top <= 0 &&
            r.Right >= d.Width && r.Bottom >= d.Height;
    }

    public static bool Covered(Desktop d)
    {
        if (!SystemParametersInfo(48, 0, out var a, 0)) return false;
        var remaining = CreateRectRgn(a.Left, a.Top, a.Right, a.Bottom);
        var cut = CreateRectRgn(0, 0, 0, 0);
        try
        {
            int budget = 512;
            for (nint w = GetTopWindow(0); w != 0 && w != d.Icons && budget-- > 0; w = GetWindow(w, 2))
            {
                if (!Native.IsWindowVisible(w) || IsIconic(w) || w == d.Host ||
                    (GetWindowLong(w, -20) & 0x80020) != 0 ||
                    (Cloaked(w, 14, out int hidden, 4) == 0 && hidden != 0)) continue;
                if (Bounds(w, 9, out var r, 16) != 0 && !GetWindowRect(w, out r)) continue;
                SetRectRgn(cut, r.Left, r.Top, r.Right, r.Bottom);
                if (CombineRgn(remaining, remaining, cut, 4) == 1) return true;
            }
            return false;
        }
        finally { DeleteObject(remaining); DeleteObject(cut); }
    }
}
