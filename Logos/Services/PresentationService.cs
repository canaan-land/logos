using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace Logos;

public interface IPresentationService
{
    event Action? Dismissed;
    void ShowText(MainViewModel model);
    Task StartDrawingAsync(AppSettings settings);
    void Dismiss();
}

internal sealed class PresentationService(Window main) : IPresentationService, IDisposable
{
    private Window? overlay;
    private HotkeyService? escape;
    private WindowState? previousState;
    private bool disposed;
    public event Action? Dismissed;

    public void ShowText(MainViewModel model)
    {
        if (overlay is null)
            Show(new DisplayWindow { DataContext = model }, ScreenCaptureService.Resolve(model.Settings.Monitor).Bounds);
    }

    public async Task StartDrawingAsync(AppSettings settings)
    {
        if (overlay is not null || previousState.HasValue) return;
        previousState = main.WindowState;
        try
        {
            main.WindowState = WindowState.Minimized;
            // Allow the desktop compositor to finish the minimize animation before capturing.
            await Task.Delay(350);
            if (disposed || !previousState.HasValue) return;
            var bounds = ScreenCaptureService.Resolve(settings.Monitor).Bounds;
            var background = ScreenCaptureService.Capture(bounds);
            Show(new DrawWindow(settings, background), bounds);
        }
        finally
        {
            if (overlay is null) RestoreMainWindow();
        }
    }

    private void Show(Window window, System.Drawing.Rectangle bounds)
    {
        overlay = window;
        window.Closed += OverlayClosed;
        window.PreviewKeyDown += OnKeyDown;
        window.PreviewMouseRightButtonUp += OnRightClick;
        try
        {
            ScreenCaptureService.Position(window, bounds);
            window.Show();
            escape ??= new HotkeyService((HwndSource)PresentationSource.FromVisual(main), Dismiss);
            escape.Register();
        }
        catch
        {
            Dismiss();
            throw;
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        Dismiss();
    }

    private void OnRightClick(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        Dismiss();
    }

    public void Dismiss() => overlay?.Close();

    private void OverlayClosed(object? sender, EventArgs e)
    {
        escape?.Release();
        overlay = null;
        RestoreMainWindow();
        Dismissed?.Invoke();
    }

    private void RestoreMainWindow()
    {
        if (!disposed && previousState is WindowState state)
        {
            main.WindowState = state;
            main.Activate();
        }
        previousState = null;
    }

    public void Dispose()
    {
        disposed = true;
        Dismiss();
        escape?.Dispose();
    }
}
