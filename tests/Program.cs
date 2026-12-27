using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Parallax;

class Checks
{
    static void Assert(bool yes, string label)
    {
        if (!yes) throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }
    static async Task Measure(string phase, Surface view, bool animate)
    {
        using var process = Process.GetCurrentProcess();
        int count = 0;
        FrameClock timer = null;
        timer = new FrameClock(() =>
        {
            timer.Start(1000d / 60);
            count++;
            double angle = count * .045;
            view.Move(25 * Math.Sin(angle), 15 * Math.Cos(angle), 1.03);
        });
        if (animate) timer.Start(1000d / 60);
        var cpu = process.TotalProcessorTime;
        var clock = Stopwatch.StartNew();
        await Task.Delay(8000);
        timer.Dispose();
        process.Refresh();
        Console.WriteLine($"{phase}: {clock.Elapsed.TotalSeconds:F1}s cpu={(process.TotalProcessorTime - cpu).TotalSeconds / clock.Elapsed.TotalSeconds / Environment.ProcessorCount * 100:F3}% working={process.WorkingSet64 / 1048576d:F1} MiB private={process.PrivateMemorySize64 / 1048576d:F1} MiB handles={process.HandleCount} updates={count / clock.Elapsed.TotalSeconds:F1}/s");
    }
    static async Task Run(bool live)
    {
        var legacy = System.Text.Json.JsonSerializer.Deserialize<Options>("{}");
        Assert(!legacy.ColoredTrayIcon, "existing settings use monochrome by default");
        legacy.ColoredTrayIcon = true;
        var saved = System.Text.Json.JsonSerializer.Serialize(legacy);
        Assert(System.Text.Json.JsonSerializer.Deserialize<Options>(saved).ColoredTrayIcon, "colored tray preference persists");
        Assert(Motion.Target(0, 2560, 25) == 25 && Motion.Target(2559, 2560, 25) == -25, "opposite direction");
        Assert(Motion.Zoom(103, 25, 15, 2560, 1440) == 1.03 && Motion.Zoom(100, 100, 100, 800, 600) > 1.33, "overscan");
        Assert(Motion.Reveal(0) == 0 && Motion.Reveal(350) == .5 && Motion.Reveal(700) == 1 &&
            Motion.Reveal(800) == 1, "native crop to configured framing");
        double last = 0;
        for (int ms = 0; ms <= 700; ms++)
        {
            double amount = Motion.Reveal(ms);
            double scale = 1 + (Motion.Zoom(101, 12, 12, 2560, 1440) - 1) * amount;
            if (amount < last || amount - last > .0022 || (scale - 1) * 720 + 1e-9 < 12 * amount)
                throw new Exception("Discontinuous or exposed wallpaper edge");
            last = amount;
        }
        Assert(last == 1, "bounded motion and full coverage during reveal");
        var m = new Motion();
        for (int i = 0; i < 60; i++) m.Step(-25, 15, 17, 140);
        Assert(m.X < -24.9 && m.Y > 14.9, "convergence");
        for (int i = 0; i < 60; i++) m.Step(0, 0, 17, 140);
        Assert(m.X == 0 && m.Y == 0, "recenter");
        foreach (int fps in new[] {30, 60, 120})
        {
            var cursor = new Motion();
            double frame = 1000d / fps;
            for (int i = 0; i < fps * 2; i++) cursor.Track(true, 0, 12, false, frame, 140);
            cursor.Track(false, 0, -12, false, 120, 140);
            Assert(cursor.Y == 12, "hold offset over another program");
            bool again = cursor.Track(true, 0, -12, false, 120, 140);
            Assert(again && cursor.Y == 12, "no first-frame jump at " + fps + " FPS");
            double peak = 0;
            for (int i = 0; i < fps * 2; i++)
            {
                double before = cursor.Y;
                cursor.Track(true, 0, -12, false, frame, 140);
                if (cursor.Y > before || cursor.Y < -12) throw new Exception("Re-entry overshoot");
                peak = Math.Max(peak, before - cursor.Y);
            }
            Console.WriteLine($"{fps} FPS peak step {peak:F3} px");
            Assert(cursor.Y == -12 && peak < 80 / (double)fps, "smooth arrival");
            cursor.Suspend();
            cursor.Track(true, 0, 12, false, 500, 140);
            Assert(cursor.Y == -12, "resume after occlusion");
            for (int i = 0; i < fps * 2; i++) cursor.Track(false, 0, 0, true, frame, 140);
            Assert(cursor.Y == 0, "optional return to center");

            var sweep = new Motion();
            for (int i = 0; i < fps * 2; i++) sweep.Track(true, -12, 0, false, frame, 140);
            for (int i = 1; i <= fps / 5; i++)
                sweep.Track(true, -12 + 8.0 * i / (fps / 5), 0, false, frame, 140);
            double edge = sweep.X;
            double speed = 0;
            for (int i = 0; i < fps / 10; i++)
            {
                double before = sweep.X;
                sweep.Track(false, 12, 12, false, frame, 140);
                double delta = sweep.X - before;
                if (delta <= 0 || (i > 0 && delta >= speed) || sweep.Y != 0)
                    throw new Exception("Unexpected coast");
                speed = delta;
            }
            double exit = sweep.X;
            sweep.Track(true, 4, 0, false, frame, 140);
            Assert(sweep.X > exit && sweep.X - exit < speed, "continuous quick crossing at " + fps + " FPS");
            Console.WriteLine($"Edge {edge:F2}, after 100 ms {exit:F2}, first frame back {sweep.X:F2}");
            for (int i = 0; i < fps * 2; i++) sweep.Track(true, 4, 0, false, frame, 140);
            Assert(sweep.X == 4, "settles after crossing");
            sweep.Track(true, 10, 0, false, frame, 140);
            for (int i = 0; i < fps * 2; i++) sweep.Track(false, -12, 12, false, frame, 140);
            Assert(sweep.X == 10 && sweep.Y == 0, "long hover settles at last desktop target");
            for (int i = 0; i < 500; i++)
            {
                double goal = i % 30 < 15 ? 12 : -12;
                sweep.Track(i % 15 < 10, goal, -goal, false, frame, 140);
                if (!(Math.Abs(sweep.X) <= 12 && Math.Abs(sweep.Y) <= 12))
                    throw new Exception("Repeated reversal exceeded displacement limits");
            }
            sweep.Suspend();
            double held = sweep.X;
            Assert(!sweep.Track(false, 0, 0, false, 500, 140) && sweep.X == held, "suspension cancels coast");
        }
        if (!live) return;
        var d = Desktop.Find() ?? throw new Exception("No safe host");
        var wall = Wallpaper.Current().Value;
        Console.WriteLine($"{d} mode={wall.Mode} tier={RenderCapability.Tier >> 16} covered={Coverage.Covered(d)} fullscreen={Coverage.Fullscreen(d)}");
        Wallpaper simulated = wall;
        using var engine = new Engine(new Options(), () => simulated);
        for (int i = 0; i < 100 && engine.Layer == null; i++) await Task.Delay(100);
        var view = engine.Layer ?? throw new Exception("No surface");
        Assert(view.Valid && Native.IsWindowVisible(view.Handle), "visible Explorer child");
        int hits = 0;
        for (int x = 10; x < d.Width; x += 80)
            for (int y = 10; y < d.Height; y += 80)
            {
                nint hit = Native.WindowFromPoint(new Pixel { X = x, Y = y });
                if (hit == view.Handle) throw new Exception("Unexpected input");
                if (Native.GetAncestor(hit, 2) == d.Icons) hits++;
            }
        Console.WriteLine($"Icon host hit samples={hits}");
        engine.Changed();
        await Task.Delay(1200);
        Assert(engine.Layer == view, "unchanged refresh keeps surface");
        Console.WriteLine($"blocked={engine.Blocked}");
        if (!Array.Exists(Environment.GetCommandLineArgs(), a => a == "--stress"))
        {
            await Measure("normal", view, false);
            engine.Apply(true);
            await Measure("forced motion", view, true);
            await Measure("paused", view, false);
        }
        var old = view.Handle;
        engine.Changed(true);
        await Task.Delay(2500);
        Assert(engine.Layer?.Valid == true && engine.Layer.Handle != old, "recreated own child");
        using var process = Process.GetCurrentProcess();
        void Snapshot()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            process.Refresh();
            Console.WriteLine($"Handles={process.HandleCount} private={process.PrivateMemorySize64 / 1048576d:F1} MiB");
        }
        Snapshot();
        var same = engine.Layer;
        var oldImages = new System.Collections.Generic.List<WeakReference>();
        for (int cycle = 0; cycle < 10; cycle++)
        {
            oldImages.Add(new WeakReference(same.Image));
            simulated = wall with { Stamp = wall.Stamp + cycle + 1 };
            engine.Changed();
            await Task.Delay(800);
            Assert(engine.Current == simulated && engine.Layer == same, "simulated refresh " + cycle);
            if (cycle % 5 == 4) Snapshot();
        }
        Console.WriteLine($"Previous bitmaps alive={oldImages.FindAll(r => r.IsAlive).Count}");
        for (int i = 0; i < 5; i++)
        {
            engine.Changed(true);
            await Task.Delay(950);
            Assert(engine.Layer?.Valid == true, "reattach " + (i + 1));
        }
        Snapshot();
        bool changed = false;
        var window = new SettingsWindow(engine, () => changed = true, _ => { });
        window.Show();
        await Task.Delay(1000);
        var snap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        snap.Render(window);
        var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(snap));
        System.IO.Directory.CreateDirectory("artifacts");
        using (var output = System.IO.File.Create("artifacts/settings-check.png")) png.Save(output);
        window.Horizontal.Value = 49;
        window.Rate.SelectedIndex = 2;
        Assert(changed && engine.Settings.Horizontal == 49 && engine.Settings.Fps == 120, "live settings");
        window.Close();
        Assert(engine.Layer?.Valid == true, "settings closed without detaching");
        engine.Settings.Enabled = false;
        engine.Apply(false);
        Assert(engine.Layer == null && Native.GetParent(old) == 0 && Desktop.Find() == d, "detach and shell intact");
        Assert(Wallpaper.Current() == wall, "wallpaper unchanged");
    }
    static void CheckWallpaper()
    {
        var wall = Wallpaper.Current() ?? throw new Exception("No current wallpaper");
        int w = Native.GetSystemMetrics(0), h = Native.GetSystemMetrics(1);
        var options = Options.Load();
        double scale = Motion.Zoom(options.Zoom, options.Horizontal, options.Vertical, w, h);
        using var file = System.IO.File.OpenRead(wall.FileName);
        var header = System.Windows.Media.Imaging.BitmapFrame.Create(file,
            System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation,
            System.Windows.Media.Imaging.BitmapCacheOption.None);
        Console.WriteLine($"Source {header.PixelWidth} x {header.PixelHeight}, {wall.Mode}, scale {scale:F6}");
        foreach (double zoom in new[] {scale, 1.25})
        {
            var image = (System.Windows.Media.Imaging.BitmapImage)wall.Decode(w, h, zoom);
            Console.WriteLine($"Decoded {image.PixelWidth} x {image.PixelHeight}, crop {image.SourceRect}");
            Assert(image.StreamSource is System.IO.FileStream input && input.Name == file.Name, "read selected source file");
            Assert(image.IsFrozen && image.PixelWidth <= header.PixelWidth && image.PixelHeight <= header.PixelHeight, "no decoder upscaling");
            if (wall.Mode == Layout.Fill && header.PixelWidth >= w * zoom && header.PixelHeight >= h * zoom)
                Assert(image.PixelWidth >= w * zoom && image.PixelHeight >= h * zoom, "enough pixels for zoom");
        }
    }

    static void CheckCrop()
    {
        var wall = Wallpaper.Current().Value with { Mode = Layout.Fill };
        using var file = System.IO.File.OpenRead(wall.FileName);
        var header = System.Windows.Media.Imaging.BitmapFrame.Create(file, System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation, System.Windows.Media.Imaging.BitmapCacheOption.None);
        if (header.PixelWidth < 1188 || header.PixelHeight < 2112) return;
        var image = wall.Decode(1080, 1920, 1.1);
        Console.WriteLine($"Portrait Fill {image.PixelWidth} x {image.PixelHeight}");
        Assert(image.PixelWidth >= 1188 && image.PixelHeight >= 2112, "portrait crop from current large source");
    }

    [STAThread]
    static int Main(string[] args)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += async (_, _) =>
        {
            try
            {
                if (Array.IndexOf(args, "--image") >= 0) CheckWallpaper();
                if (Array.IndexOf(args, "--portrait") >= 0) CheckCrop();
                await Run(Array.IndexOf(args, "--live") >= 0);
                app.Shutdown(0);
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); app.Shutdown(1); }
        };
        return app.Run();
    }
}
