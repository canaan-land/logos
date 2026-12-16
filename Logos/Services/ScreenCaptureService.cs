using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using Screen = System.Windows.Forms.Screen;

namespace Logos;

public sealed record MonitorChoice(string Id, string Label);

internal static class ScreenCaptureService
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);

    public static Screen Resolve(string id) =>
        Array.Find(Screen.AllScreens, screen => screen.DeviceName == id) ?? Screen.PrimaryScreen!;

    public static void Position(Window window, Rectangle bounds)
    {
        // Screen.Bounds and SetWindowPos both use physical pixels in the per-monitor DPI context.
        var handle = new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();
        if (!SetWindowPos(handle, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x0014))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }

    public static ImageBrush Capture(Rectangle bounds)
    {
        using var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppRgb);
        using (var graphics = Graphics.FromImage(bitmap))
            graphics.CopyFromScreen(bounds.Location, System.Drawing.Point.Empty, bounds.Size);

        // Copy the pixels into WPF storage directly. No native HBITMAP is allocated.
        var data = bitmap.LockBits(new Rectangle(System.Drawing.Point.Empty, bounds.Size),
            ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            var source = BitmapSource.Create(bounds.Width, bounds.Height, 96, 96, PixelFormats.Bgr32,
                null, data.Scan0, checked(data.Stride * bounds.Height), data.Stride);
            source.Freeze();
            return new ImageBrush(source) { Stretch = Stretch.Fill };
        }
        finally { bitmap.UnlockBits(data); }
    }
}
