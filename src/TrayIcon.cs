using System;
using System.Runtime.InteropServices;

namespace Parallax;

internal sealed class TrayIcon : IDisposable
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct IconData
    {
        public int Size;
        public nint Window;
        public uint Id, Flags, Message;
        public nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, Mask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Title;
        public uint InfoFlags;
        public Guid Guid;
        public nint Balloon;
    }
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(uint operation, ref IconData data);
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern uint ExtractIconEx(string file, int index, nint large, out nint small, uint count);
    [DllImport("user32")] static extern bool DestroyIcon(nint icon);
    [DllImport("user32")] static extern nint CreatePopupMenu();
    [DllImport("user32")] static extern bool DestroyMenu(nint menu);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool AppendMenu(nint menu, uint flags, nuint id, string? label);
    [DllImport("user32")] static extern int TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint owner, nint rect);
    [DllImport("user32")] static extern bool SetForegroundWindow(nint w);
    [DllImport("user32")] static extern bool PostMessage(nint w, uint msg, nint wp, nint lp);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);

    public const int Callback = 0x8021;
    public readonly int Restart = RegisterWindowMessage("TaskbarCreated");
    IconData data;
    bool installed;

    (int Size, bool DarkInk, bool Colored) glyph;
    public bool Colored => glyph.Colored;

    public TrayIcon(nint window, bool colored)
    {

        data = new IconData
        {
            Size = Marshal.SizeOf<IconData>(),
            Window = window,
            Id = 1,
            Flags = 7,
            Message = Callback,
            Tip = "Desktop Parallax",
            Title = "",
            Info = ""
        };
        RefreshGlyph(colored);
        Install();
    }

    public void RefreshGlyph(bool colored)
    {
        var size = Math.Clamp(Native.GetSystemMetrics(49), 16, 128);

        bool darkInk = !colored && TrayGlyph.LightTaskbar;
        if (glyph == (size, darkInk, colored)) return;
        var next = TrayGlyph.Create(size, darkInk, colored);
        if (next == 0)
        {
            if (data.Icon == 0) ExtractIconEx(Environment.ProcessPath!, 0, 0, out data.Icon, 1);
            return;
        }
        var old = data.Icon;
        data.Icon = next;
        glyph = (size, darkInk, colored);
        if (installed && !Shell_NotifyIcon(1, ref data)) Install();
        if (old != 0) DestroyIcon(old);
    }

    public void Install() => installed = Shell_NotifyIcon(0, ref data) || Shell_NotifyIcon(1, ref data);

    public void Update(string text)
    {
        data.Tip = text;
        if (!Shell_NotifyIcon(1, ref data)) Install();
    }

    public int Menu(bool enabled, bool paused)
    {
        if (!Native.GetCursorPos(out var p)) return 0;
        var menu = CreatePopupMenu();
        try
        {
            AppendMenu(menu, enabled ? 8u : 0, 1, "Enable parallax");
            AppendMenu(menu, enabled ? 0u : 1, 2, paused ? "Resume animation" : "Pause animation");
            AppendMenu(menu, 0x800, 0, null);
            AppendMenu(menu, 0, 3, "Settings");
            AppendMenu(menu, Startup.Enabled ? 8u : 0, 4, "Start with Windows");
            AppendMenu(menu, 0, 5, "About");
            AppendMenu(menu, 0x800, 0, null);
            AppendMenu(menu, 0, 6, "Exit");
            SetForegroundWindow(data.Window);
            return TrackPopupMenu(menu, 0x102, p.X, p.Y, 0, data.Window, 0);
        }
        finally { PostMessage(data.Window, 0, 0, 0); DestroyMenu(menu); }
    }

    public bool Installed => installed;

    public void Dispose()
    {
        Shell_NotifyIcon(2, ref data);
        DestroyIcon(data.Icon);
    }
}
