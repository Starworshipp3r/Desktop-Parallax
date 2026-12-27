using System;
using System.Windows;

using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Parallax;

internal sealed class Surface : IDisposable
{
    readonly HwndSource source;
    readonly DrawingVisual canvas = new();
    readonly ScaleTransform zoom = new();
    readonly TranslateTransform offset = new();
    readonly double dpi;
    public readonly Desktop Desktop;
    public nint Handle => source.IsDisposed ? 0 : source.Handle;
    public bool Valid => Handle != 0 && Native.GetParent(Handle) == Desktop.Host;

    public Surface(Desktop desktop, BitmapSource image, Wallpaper wall)
    {
        Desktop = desktop;
        source = new HwndSource(new HwndSourceParameters("Desktop Parallax", desktop.Width, desktop.Height)
        {
            ParentWindow = desktop.Host,
            PositionX = desktop.X,
            PositionY = desktop.Y,
            WindowStyle = 0x40000000 | 0x08000000,
            ExtendedWindowStyle = 0x08000020
        });
        Native.SetWindowText(source.Handle, "Desktop Parallax");
        dpi = source.CompositionTarget.TransformToDevice.M11;
        var transforms = new TransformGroup();
        transforms.Children.Add(zoom);
        transforms.Children.Add(offset);
        zoom.CenterX = desktop.Width / (2 * dpi);
        zoom.CenterY = desktop.Height / (2 * dpi);
        canvas.Transform = transforms;
        SetImage(image, wall);
        source.RootVisual = canvas;
    }


    internal BitmapSource Image => (BitmapSource)((ImageBrush)((GeometryDrawing)canvas.Drawing.Children[0]).Brush).ImageSource;
    public void SetImage(BitmapSource image, Wallpaper wall)
    {
        var brush = new ImageBrush(image);
        switch (wall.Mode)
        {
            case Layout.Tile:
            case Layout.Center:
                var w = image.PixelWidth / dpi;
                var h = image.PixelHeight / dpi;
                bool tile = wall.Mode == Layout.Tile;
                brush.ViewportUnits = BrushMappingMode.Absolute;
                brush.Viewport = new Rect(tile ? 0 : (Desktop.Width / dpi - w) / 2, tile ? 0 : (Desktop.Height / dpi - h) / 2, w, h);
                brush.TileMode = tile ? TileMode.Tile : TileMode.None;
                break;
            case Layout.Fit: brush.Stretch = Stretch.Uniform; break;
            case Layout.Stretch: brush.Stretch = Stretch.Fill; break;
            default: brush.Stretch = Stretch.UniformToFill; break;
        }
        uint c = wall.Background;
        source.CompositionTarget.BackgroundColor = Color.FromRgb((byte)c, (byte)(c >> 8), (byte)(c >> 16));
        brush.Freeze();
        using var dc = canvas.RenderOpen();
        dc.DrawRectangle(brush, null, new Rect(0, 0, Desktop.Width / dpi, Desktop.Height / dpi));
    }

    public void Show() => Native.ShowWindow(Handle, 4);
    public void Move(double x, double y, double scale)
    {
        if (zoom.ScaleX != scale) zoom.ScaleX = zoom.ScaleY = scale;
        offset.X = x / dpi;
        offset.Y = y / dpi;
    }

    public void Dispose()
    {
        if (!source.IsDisposed) source.Dispose();
        using var dc = canvas.RenderOpen();
    }
}
