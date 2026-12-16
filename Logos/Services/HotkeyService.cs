using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Logos;

internal sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312, EscapeId = 1, VkEscape = 0x1B;
    private readonly HwndSource source;
    private readonly Action dismiss;
    private bool registered;

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd, int id);

    public HotkeyService(HwndSource source, Action dismiss)
    {
        this.source = source;
        this.dismiss = dismiss;
        source.AddHook(OnMessage);
    }

    // If another application owns Esc, local keyboard and right-click handlers remain available.
    public void Register() => registered = registered || RegisterHotKey(source.Handle, EscapeId, 0, VkEscape);

    private IntPtr OnMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (registered && msg == WmHotkey && wParam.ToInt32() == EscapeId)
        {
            handled = true;
            dismiss();
        }
        return IntPtr.Zero;
    }

    public void Release()
    {
        if (registered) UnregisterHotKey(source.Handle, EscapeId);
        registered = false;
    }

    public void Dispose()
    {
        Release();
        source.RemoveHook(OnMessage);
    }
}
