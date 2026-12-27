using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Interop;


namespace Parallax;

internal static class Program
{
    [STAThread]
    static int Main()
    {
        using var single = new Mutex(true, @"Local\DesktopParallax.4CC4CB67", out bool first);
        if (!first) return 0;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) Log.Error(ex); };
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        using var tray = new Tray();
        return app.Run();
    }
}

internal sealed class Tray : IDisposable
{
    readonly Engine engine = new(Options.Load());
    readonly TrayIcon icon;
    readonly HwndSource events;
    readonly DispatcherTimer save = new() { Interval = TimeSpan.FromMilliseconds(350) };
    SettingsWindow? window;

    public Tray()
    {
        events = new HwndSource(new HwndSourceParameters("Desktop Parallax events", 0, 0)
        { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80 });
        Native.SetWindowText(events.Handle, "Desktop Parallax events");
        events.AddHook(Message);
        save.Tick += (_, _) => Save();
        icon = new TrayIcon(events.Handle, engine.Settings.ColoredTrayIcon);
        retry.Tick += (_, _) => InstallIcon();
        if (!icon.Installed) retry.Start();
        events.AddHook(TrayMessage);
    }

    readonly DispatcherTimer retry = new() { Interval = TimeSpan.FromSeconds(3) };

    void InstallIcon()
    {
        icon.Install();
        if (icon.Installed) retry.Stop();
        else retry.Start();
    }

    nint TrayMessage(nint hwnd, int msg, nint wp, nint lp, ref bool handled)
    {
        if (msg == icon.Restart && msg != 0) { InstallIcon(); engine.Changed(true); }
        if (msg != TrayIcon.Callback) return 0;
        handled = true;
        if (lp == 0x203) Open();
        if (lp != 0x205) return 0;
        switch (icon.Menu(engine.Settings.Enabled, engine.Paused))
        {
            case 1: engine.Settings.Enabled = !engine.Settings.Enabled; Update(false); break;
            case 2: Update(!engine.Paused, false); break;
            case 3: Open(); break;
            case 4: SetStartup(!Startup.Enabled); break;
            case 5: MessageBox.Show("Desktop Parallax   1.0.0\n\nMouse-driven depth for your Windows wallpaper.\nWindows continues to manage the slideshow.\n\nDouble-click the tray icon for settings.", "About Desktop Parallax", MessageBoxButton.OK, MessageBoxImage.Information); break;
            case 6: Application.Current.Dispatcher.BeginInvoke(() => Application.Current.Shutdown()); break;
        }
        return 0;
    }
    nint Message(nint hwnd, int msg, nint wp, nint lp, ref bool handled)
    {
        switch (msg)
        {
            case 0x0010: handled = true; Application.Current.Dispatcher.BeginInvoke(() => Application.Current.Shutdown()); break;
            case 0x031A: icon.RefreshGlyph(engine.Settings.ColoredTrayIcon); break;
            case 0x001A: icon.RefreshGlyph(engine.Settings.ColoredTrayIcon); engine.Changed(); break;
            case 0x007E:
            case 0x02E0: icon.RefreshGlyph(engine.Settings.ColoredTrayIcon); engine.Changed(true); break;
            case 0x0218 when wp == 18 || wp == 7: engine.Changed(true); break;
        }
        return 0;
    }

    void Open()
    {
        if (window == null)
        {
            window = new SettingsWindow(engine, () => Update(engine.Paused), SetStartup);
            window.Closed += (_, _) => window = null;
            window.Show();
        }
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
    }

    void Update(bool paused, bool persist = true)
    {
        if (icon.Colored != engine.Settings.ColoredTrayIcon) icon.RefreshGlyph(engine.Settings.ColoredTrayIcon);
        engine.Apply(paused);
        icon.Update(!engine.Settings.Enabled ? "Desktop Parallax (disabled)" :
            paused ? "Desktop Parallax (paused)" : "Desktop Parallax");
        if (!persist) return;
        save.Stop();
        save.Start();
    }

    void SetStartup(bool on)
    {
        try { Startup.Set(on); }
        catch (Exception e) { Log.Error(e); MessageBox.Show(e.Message, "Could not update startup"); }
        window?.SyncStartup();
    }

    void Save()
    {
        save.Stop();
        try { engine.Settings.Save(); }
        catch (Exception e) { Log.Error(e); MessageBox.Show("Could not save your preferences.", "Desktop Parallax"); }
    }

    public void Dispose()
    {
        if (save.IsEnabled) Save();
        retry.Stop();
        icon.Dispose();
        events.Dispose();
        engine.Dispose();
    }
}
