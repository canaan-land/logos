using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Logos;

internal sealed class ClipboardService : IDisposable
{
    private const int WmClipboardUpdate = 0x031D;
    private readonly HwndSource source;
    private readonly Func<string, bool> consume;

    [DllImport("user32.dll")] private static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();

    public ClipboardService(HwndSource source, Func<string, bool> consume)
    {
        this.source = source;
        this.consume = consume;
        source.AddHook(OnMessage);
        Listening = AddClipboardFormatListener(source.Handle);
    }

    public bool Listening { get; }

    public static string Read()
    {
        try { return Clipboard.GetText(); }
        catch (ExternalException) { return ""; }
    }

    private IntPtr OnMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmClipboardUpdate)
        {
            var version = GetClipboardSequenceNumber();
            var text = Read();
            if (text.Length != 0 && consume(text) && version != 0 && version == GetClipboardSequenceNumber())
            {
                try { Clipboard.Clear(); }
                catch (ExternalException) { /* Another application owns the clipboard. */ }
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (Listening) RemoveClipboardFormatListener(source.Handle);
        source.RemoveHook(OnMessage);
    }
}
