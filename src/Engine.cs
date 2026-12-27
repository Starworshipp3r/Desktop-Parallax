using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Parallax;

internal sealed class Engine : IDisposable
{
    readonly FrameClock frames;
    readonly DispatcherTimer health = new() { Interval = TimeSpan.FromSeconds(2) };
    readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromMilliseconds(400) };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Motion motion = new();
    Surface? surface;
    readonly Func<Wallpaper?> read;
    Wallpaper? current;
    internal Wallpaper? Current => current;
    bool loading, pending, disposed, blocked;
    long retryAfter;
    double decodedScale;
    long lastRead = -60000, lastRequest = -60000, nextCover;
    double previous, revealStart = double.NegativeInfinity;
    long fadeStart = -1, nextHostCheck;
    bool hidden;
    internal Options Settings;
    public bool Paused { get; private set; }
    internal Surface? Layer => surface;
    internal bool Blocked => blocked;

    public Engine(Options settings, Func<Wallpaper?>? source = null)
    {
        read = source ?? Wallpaper.Current;
        Settings = settings;
        health.Tick += (_, _) => Check();
        refresh.Tick += (_, _) => { refresh.Stop(); Check(true); };
        frames = new FrameClock(Animate);
        health.Start();
        Dispatcher.CurrentDispatcher.BeginInvoke(() => Check(true));
    }

    public void Changed(bool rebuild = false)
    {
        if (rebuild) Detach();
        if (fadeStart < 0) ScheduleRefresh(400);
    }

    void ScheduleRefresh(int milliseconds)
    {
        refresh.Stop();
        refresh.Interval = TimeSpan.FromMilliseconds(milliseconds);
        refresh.Start();
    }

    public void Apply(bool pause)
    {
        Paused = pause;
        if (surface != null && Scale(surface.Desktop) > decodedScale && fadeStart < 0)
            ScheduleRefresh(300);
        if (!Settings.Enabled) Detach();
        if (pause) { motion.Suspend(); frames.Stop(); }
        Check();
    }

    void Detach()
    {
        frames.Stop();
        surface?.Dispose();
        surface = null;
        hidden = false;
        fadeStart = -1;
        current = null;
        motion.Suspend();
        motion.X = motion.Y = 0;
    }

    async void Check(bool force = false)
    {
        if (disposed || !Settings.Enabled) return;
        if (loading) { pending = true; return; }
        loading = true;
        try
        {
            var now = clock.ElapsedMilliseconds;
            bool request = surface == null && now - lastRequest >= 30000;
            if (request) lastRequest = now;
            var found = Desktop.Find(request);
            // Explorer puts a temporary WorkerW in front of the permanent one during its slideshow fade.
            if (surface is { Valid: true } layer && found is Desktop front &&
                front.Icons == layer.Desktop.Icons && front.Host != layer.Desktop.Host &&
                Native.IsWindowVisible(layer.Desktop.Host))
            {
                if (fadeStart < 0) fadeStart = now;
                long elapsed = now - fadeStart;
                if (elapsed < 3000)
                {
                    frames.Stop();
                    if (elapsed >= 920 && !hidden) HideForHandoff(layer);
                    ScheduleRefresh(40);
                    return;
                }
            }
            if (fadeStart >= 0)
            {
                fadeStart = -1;
                force = true;
                if (surface is { Valid: true } previousLayer && !hidden) HideForHandoff(previousLayer);
            }
            if (surface != null && (!surface.Valid || surface.Desktop != found)) Detach();
            if (found is not Desktop d) return;
            if (!force && surface == null && now < retryAfter) return;
            if (force || now - lastRead >= 60000 || surface == null)
            {
                var wall = read();
                lastRead = now;
                if (wall == null) { retryAfter = now + 30000; Detach(); return; }
                double scale = Scale(d);
                bool newImage = wall != current || surface == null;
                if (newImage || scale > decodedScale)
                {
                    var image = await Task.Run(() => wall.Value.Decode(d.Width, d.Height, scale));
                    if (disposed || !Settings.Enabled) return;
                    if (Desktop.Find() != d) { ScheduleRefresh(40); return; }
                    if (surface == null)
                    {
                        surface = new Surface(d, image, wall.Value);
                        hidden = true;
                    }
                    else surface.SetImage(image, wall.Value);
                    if (newImage) revealStart = clock.Elapsed.TotalMilliseconds;
                    decodedScale = scale;
                    retryAfter = 0;
                    current = wall;
                }
            }
            if (surface != null && hidden)
            {
                revealStart = clock.Elapsed.TotalMilliseconds;
                surface.Move(0, 0, 1);
                surface.Show();
                hidden = false;
            }
            if (surface != null && !Paused)
            {
                nextCover = 0;
                Animate();
            }
        }
        catch (Exception ex)
        {
            retryAfter = clock.ElapsedMilliseconds + 10000;
            Log.Error(ex);
            if (hidden || surface?.Valid != true) Detach();
        }
        finally
        {
            loading = false;
            if (pending && !disposed) { pending = false; Changed(); }
        }
    }

    void HideForHandoff(Surface layer)
    {
        frames.Stop();
        Native.ShowWindow(layer.Handle, 0);
        hidden = true;
    }

    double Scale(Desktop d) => Motion.Zoom(Settings.Zoom, Settings.Horizontal, Settings.Vertical, d.Width, d.Height);

    void Animate()
    {
        var view = surface;
        if (view == null || hidden || fadeStart >= 0 || Paused || !view.Valid) { frames.Stop(); return; }
        var d = view.Desktop;
        double now = clock.Elapsed.TotalMilliseconds;
        if (now >= nextCover)
        {
            blocked = (Settings.Fullscreen && Coverage.Fullscreen(d)) || (Settings.Obscured && Coverage.Covered(d));
            nextCover = (long)now + 500;
        }
        if (!loading && now >= nextHostCheck)
        {
            nextHostCheck = (long)now + (blocked ? 500 : 100);
            if (Native.FindWindowEx(0, d.Icons, "WorkerW") != d.Host && Desktop.Find() != d)
            {
                Check(true);
                return;
            }
        }
        if (blocked) { motion.Suspend(); frames.Start(500); return; }
        double period = 1000d / Settings.Fps;
        if (now - previous < period) { frames.Start(period - (now - previous)); return; }
        bool active = d.Cursor(out var p);
        double x = active ? Motion.Target(p.X, d.Width, Settings.Horizontal) : 0;
        double y = active ? Motion.Target(p.Y, d.Height, Settings.Vertical) : 0;
        bool moving = motion.Track(active, x, y, Settings.Center, now - previous, Settings.Smoothing);
        previous = now;
        double amount = Motion.Reveal(now - revealStart);
        view.Move(motion.X * amount, motion.Y * amount, 1 + (Scale(d) - 1) * amount);
        frames.Start(moving || amount < 1 ? period : active ? 40 : 120);
    }

    public void Dispose()
    {
        disposed = true;
        health.Stop();
        refresh.Stop();
        Detach();
        frames.Dispose();
    }
}
