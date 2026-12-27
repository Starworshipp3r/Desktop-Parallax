using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace Parallax;

internal enum Layout { Center, Tile, Stretch, Fit, Fill, Span }

internal readonly record struct Wallpaper(string FileName, Layout Mode, uint Background, long Stamp)
{
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopWallpaper
    {
        void ReservedSetWallpaper();
        void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] out string file);
        void GetMonitorDevicePathAt(uint i, [MarshalAs(UnmanagedType.LPWStr)] out string id);
        void GetMonitorDevicePathCount(out uint count);
        void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string id, out RectI rect);
        void ReservedSetBackgroundColor();
        void GetBackgroundColor(out uint color);
        void ReservedSetPosition();
        void GetPosition(out Layout mode);
    }

    static readonly string Cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Microsoft\Windows\Themes\TranscodedWallpaper");

    public static Wallpaper? Current()
    {
        var type = Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD"), true)!;
        var shell = (IDesktopWallpaper)Activator.CreateInstance(type)!;
        try
        {
            shell.GetMonitorDevicePathCount(out var count);
            for (uint i = 0; i < count; i++)
            {
                shell.GetMonitorDevicePathAt(i, out var id);
                shell.GetMonitorRECT(id, out var bounds);
                if (bounds.Left != 0 || bounds.Top != 0 || bounds.Right <= 0) continue;
                shell.GetWallpaper(id, out var path);
                if (string.IsNullOrEmpty(path)) return null;
                shell.GetPosition(out var mode);
                shell.GetBackgroundColor(out var color);
                if (path.StartsWith(@"\\") || new DriveInfo(path).DriveType == DriveType.Network ||
                    !File.Exists(path) || (File.GetAttributes(path) & FileAttributes.Offline) != 0)
                    path = Cache;
                return new(path, mode, color, File.GetLastWriteTimeUtc(path).Ticks);
            }
            return null;
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }

    public BitmapSource Decode(int w, int h, double scale)
    {
        try { return Read(FileName, w, h, scale); }
        catch (Exception e) when (FileName != Cache &&
            e is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or ArgumentException or COMException)
        {
            Log.Error(e);
            return Read(Cache, w, h, scale);
        }
    }

    BitmapSource Read(string path, int w, int h, double scale)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        if (Mode is not (Layout.Center or Layout.Tile))
        {
            var header = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            int width = header.PixelWidth, height = header.PixelHeight;
            stream.Position = 0;
            if (Mode is Layout.Fill or Layout.Span)
            {
                // Crop in source pixels so the resize keeps only the part visible during the native handoff.
                int cw = Math.Clamp((int)Math.Round(height * (double)w / h), 1, width);
                int ch = Math.Clamp((int)Math.Round(width * (double)h / w), 1, height);
                if (cw != width || ch != height)
                    image.SourceRect = new System.Windows.Int32Rect((width - cw) / 2, (height - ch) / 2, cw, ch);
                width = cw;
                height = ch;
            }

            int targetW = (int)Math.Ceiling(w * scale);
            int targetH = (int)Math.Ceiling(h * scale);
            if (Mode == Layout.Stretch)
            {
                image.DecodePixelWidth = Math.Min(width, targetW);
                image.DecodePixelHeight = Math.Min(height, targetH);
            }
            else
            {
                double byHeight = targetH * (double)width / height;
                double needed = Mode == Layout.Fit ? Math.Min(targetW, byHeight) : Math.Max(targetW, byHeight);
                image.DecodePixelWidth = (int)Math.Min(width, Math.Ceiling(needed));
            }
        }
        image.EndInit();
        image.Freeze();
        return image;
    }
}
