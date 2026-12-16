using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Logos
{
    /// <summary>
    /// DisplayWindow.xaml 的互動邏輯
    /// </summary>
    public partial class DisplayWindow : Window
    {
        public DisplayWindow()
        {
            InitializeComponent();

            DisplayText.RenderTransform = new TranslateTransform();
            DisplayText.LostMouseCapture += (_, _) => savedPosition = null;
        }

        private Point? savedPosition;

        private void DisplayText_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var control = (UIElement)sender;
            savedPosition = e.GetPosition(this);
            control.CaptureMouse();
        }

        private void DisplayText_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            savedPosition = null;
            var control = (UIElement)sender;
            control.ReleaseMouseCapture();
        }

        private void DisplayText_MouseMove(object sender, MouseEventArgs e)
        {
            if (savedPosition.HasValue)
            {
                Point currentPosition = e.GetPosition(this);
                if (currentPosition.Equals(savedPosition.Value))
                {
                    return;
                }
                var control = (UIElement)sender;
                var transform = (TranslateTransform)control.RenderTransform;
                transform.X += currentPosition.X - savedPosition.Value.X;
                transform.Y += currentPosition.Y - savedPosition.Value.Y;
                savedPosition = currentPosition;
            }
        }

        private void DisplayText_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var control = (FrameworkElement)sender;
            var displayData = ((MainViewModel)DataContext).Settings;
            if (control.ActualWidth > 0 && control.ActualHeight > 0)
            {
                Point pointOld = e.GetPosition(control);
                double ratioX = pointOld.X / control.ActualWidth;
                double ratioY = pointOld.Y / control.ActualHeight;
                displayData.FontSize += e.Delta / 120.0 * 6;
                control.UpdateLayout();
                Point pointNew = new(
                        control.ActualWidth * ratioX, control.ActualHeight * ratioY);
                Vector pointDiff = Point.Subtract(pointNew, pointOld);
                var transform = (TranslateTransform)control.RenderTransform;
                transform.X -= pointDiff.X;
                transform.Y -= pointDiff.Y;
            }
        }
    }
}
