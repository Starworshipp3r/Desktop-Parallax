using System;
using System.IO;
using System.Text.Json;

namespace Parallax;

internal sealed class Options
{
    public bool Enabled { get; set; } = true;
    public int Horizontal { get; set; } = 25;
    public int Vertical { get; set; } = 15;
    public int Smoothing { get; set; } = 140;
    public int Zoom { get; set; } = 103;
    public int Fps { get; set; } = 60;
    public bool Obscured { get; set; } = true;
    public bool Fullscreen { get; set; } = true;
    public bool Center { get; set; } = true;
    public bool ColoredTrayIcon { get; set; }
    public static string FileName => Path.Combine(Log.Folder, "settings.json");

    public static Options Load()
    {
        try
        {
            if (File.Exists(FileName))
            {
                var o = JsonSerializer.Deserialize<Options>(File.ReadAllText(FileName)) ?? new();
                o.Horizontal = Math.Clamp(o.Horizontal, 0, 100);
                o.Vertical = Math.Clamp(o.Vertical, 0, 100);
                o.Smoothing = Math.Clamp(o.Smoothing, 30, 600);
                o.Zoom = Math.Clamp(o.Zoom, 100, 125);
                if (o.Fps is not (30 or 60 or 120)) o.Fps = 60;
                return o;
            }
        }
        catch (Exception e) { Log.Error(e); }
        return new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Log.Folder);
        File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(this));
        File.Move(FileName + ".tmp", FileName, true);
    }
}
