using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Logos;

public partial class DisplayWindow : Window
{
    private readonly TranslateTransform translation = new();
    private readonly DispatcherTimer zoomTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private Point? dragOrigin;
    private DisplayPosition? pending;

    public DisplayWindow()
    {
        InitializeComponent();
        DisplayText.RenderTransform = translation;
        Surface.SizeChanged += (_, _) => RestorePosition();
        DisplayText.SizeChanged += (_, _) => RestorePosition();
        Loaded += (_, _) => RestorePosition();
        DisplayText.LostMouseCapture += (_, _) =>
        {
            dragOrigin = null;
            SavePosition();
        };
        zoomTimer.Tick += (_, _) => SavePosition();
    }

    private void RestorePosition()
    {
        if (DataContext is not MainViewModel model) return;
        var position = pending ?? model.Settings.DisplayPosition;
        Place(position.X * Surface.ActualWidth, position.Y * Surface.ActualHeight);
    }

    private void Place(double x, double y)
    {
        translation.X = DisplayPosition.Constrain(x, Surface.ActualWidth, DisplayText.ActualWidth);
        translation.Y = DisplayPosition.Constrain(y, Surface.ActualHeight, DisplayText.ActualHeight);
    }

    private void MoveTo(double x, double y)
    {
        if (Surface.ActualWidth <= 0 || Surface.ActualHeight <= 0) return;
        Place(x, y);
        pending = new DisplayPosition(translation.X / Surface.ActualWidth, translation.Y / Surface.ActualHeight);
    }

    private void SavePosition()
    {
        zoomTimer.Stop();
        if (pending is not DisplayPosition position || DataContext is not MainViewModel model) return;
        pending = null;
        model.Settings.DisplayPosition = position;
    }

    protected override void OnClosed(EventArgs e)
    {
        SavePosition();
        base.OnClosed(e);
    }

    private void DisplayText_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DisplayText.CaptureMouse())
            dragOrigin = e.GetPosition(DisplayText);
    }

    private void DisplayText_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) =>
        DisplayText.ReleaseMouseCapture();

    private void DisplayText_MouseMove(object sender, MouseEventArgs e)
    {
        if (dragOrigin is not Point origin) return;
        var cursor = e.GetPosition(Surface);
        MoveTo(cursor.X - origin.X, cursor.Y - origin.Y);
    }

    private void DisplayText_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (DisplayText.ActualWidth <= 0 || DisplayText.ActualHeight <= 0) return;
        var cursor = e.GetPosition(Surface);
        var point = e.GetPosition(DisplayText);
        double ratioX = point.X / DisplayText.ActualWidth;
        double ratioY = point.Y / DisplayText.ActualHeight;
        ((MainViewModel)DataContext).Settings.FontSize += e.Delta / 120.0 * 6;
        DisplayText.UpdateLayout();
        MoveTo(cursor.X - DisplayText.ActualWidth * ratioX, cursor.Y - DisplayText.ActualHeight * ratioY);
        zoomTimer.Stop();
        zoomTimer.Start();
    }
}
