using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace Logos;

public partial class DrawWindow : Window
{
    public DrawWindow(AppSettings settings, ImageBrush background)
    {
        InitializeComponent();
        DrawPanel.Background = background;
        DrawPanel.DefaultDrawingAttributes = new DrawingAttributes
        {
            Color = (Color)ColorConverter.ConvertFromString(settings.PenColor),
            Width = settings.PenWidth,
            Height = settings.PenWidth,
            IgnorePressure = true,
            StylusTip = StylusTip.Ellipse
        };
    }
}
