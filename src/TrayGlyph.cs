using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Parallax;

internal static class TrayGlyph
{
    [DllImport("user32")]
    static extern nint CreateIconFromResourceEx(byte[] data, int size, bool icon, uint version, int width, int height, uint flags);

    public static bool LightTaskbar => Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
        "SystemUsesLightTheme", 0) is 1;

    public static nint Create(int size, bool darkInk)
    {
        // A Win32 icon DIB stores bottom-up BGRA pixels followed by a padded 1-bit mask.
        var data = new byte[40 + size * size * 4 + ((size + 31) / 32) * 4 * size];
        var header = MemoryMarshal.Cast<byte, int>(data.AsSpan(0, 40));
        header[0] = 40;
        header[1] = size;
        header[2] = size * 2;
        header[3] = 1 | (32 << 16);

        int stroke = Math.Max(1, (size + 7) / 16);
        int offset = (size * 3 + 8) / 16;
        int margin = stroke;
        int width = size - offset;
        int height = size - offset - 2 * margin;
        int gap = Math.Max(1, offset - 2 * stroke);
        uint ink = darkInk ? 0xFF000000u : 0xFFFFFFFFu;
        var pixels = MemoryMarshal.Cast<byte, uint>(data.AsSpan(40, size * size * 4));

        bool Frame(int x, int y) =>
            x >= 0 && x < width && y >= 0 && y < height &&
            (x < stroke || x >= width - stroke || y < stroke || y >= height - stroke);

        // Snap both outlines to the pixel grid and leave a clear gap around the front frame.
        for (int y = margin; y < size - margin; y++)
            for (int x = 0; x < size; x++)
            {
                bool front = Frame(x, y - margin - offset);
                bool rear = (x >= width + gap || y < margin + offset - gap) && Frame(x - offset, y - margin);
                if (front || rear) pixels[(size - 1 - y) * size + x] = ink;
            }
        return CreateIconFromResourceEx(data, data.Length, true, 0x30000, size, size, 0);
    }
}
