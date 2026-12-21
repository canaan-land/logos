using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace Logos
{
    public enum PageId { Text, Draw, Settings, About }

    public partial class MainWindow
    {
        private readonly SettingsService store = SettingsService.CreateDefault();
        private readonly Dictionary<PageId, UserControl> pages = [];
        private readonly PresentationService presentation;
        private readonly MainViewModel model;
        private ClipboardService? clipboard;

        public MainWindow()
        {
            InitializeComponent();
            presentation = new PresentationService(this);
            model = new MainViewModel(store.Load(), presentation, ShowWarning, ClipboardService.Read);
            DataContext = model;
            ThemeService.Apply(this, model.Settings.Theme);
            model.Settings.PropertyChanged += SettingsChanged;
            PreviewMouseWheel += Slider_MouseWheel;
            MenuList.SelectedItem = TextItem;
        }

        private void SettingsChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppSettings.AutoDetect))
                UpdateClipboardListener();
            if (e.PropertyName == nameof(AppSettings.Theme))
                ThemeService.Apply(this, model.Settings.Theme);
            if (e.PropertyName is nameof(AppSettings.Theme) or nameof(AppSettings.ClearClipboard)
                or nameof(AppSettings.Monitor) or nameof(AppSettings.DisplayPosition))
                SaveSettings();
        }

        private void UpdateClipboardListener()
        {
            clipboard?.Dispose();
            clipboard = null;
            if (model.Settings.AutoDetect && PresentationSource.FromVisual(this) is HwndSource source)
            {
                clipboard = new ClipboardService(source, model.HandleClipboard);
                if (!clipboard.Listening)
                    Dispatcher.InvokeAsync(() => ShowWarning("無法自動偵測剪貼簿，請使用「貼上經節」。"));
            }
        }

        private void SaveSettings()
        {
            if (!store.TrySave(model.Settings))
                ShowWarning("無法儲存 LOGOS.json，請檢查資料夾的寫入權限。");
        }

        private void ShowWarning(string text) =>
            MessageBox.Show(this, text, model.ProductName, MessageBoxButton.OK, MessageBoxImage.Warning);

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (e.Cancel) return;
            clipboard?.Dispose();
            presentation.Dispose();
            model.Settings.PropertyChanged -= SettingsChanged;
            SaveSettings();
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            UpdateClipboardListener();
            // Keep the non-client frame under DWM control even with a custom caption.
            const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
            const int DWMWCP_ROUND = 2;
            int preference = DWMWCP_ROUND;
            DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,
                DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));

            // Measure the initial page once, without adding a native title bar to the custom frame.
            LayoutRoot.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Width = Math.Ceiling(LayoutRoot.DesiredSize.Width);
            Height = Math.Ceiling(LayoutRoot.DesiredSize.Height);
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

        private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
                SystemCommands.RestoreWindow(this);
            else
                SystemCommands.MaximizeWindow(this);
        }

        private void Close_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

        private void MenuList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MenuList.SelectedItem is not ListBoxItem { DataContext: PageId id }) return;
            if (!pages.TryGetValue(id, out var page))
            {
                page = id switch
                {
                    PageId.Text => new TextContent(),
                    PageId.Draw => new DrawContent(),
                    PageId.Settings => new SettingsContent(),
                    PageId.About => new AboutContent(),
                    _ => throw new ArgumentOutOfRangeException(nameof(id))
                };
                page.DataContext = model;
                pages.Add(id, page);
            }
            ContentArea.Content = page;
        }

        private static void Slider_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.OriginalSource is not DependencyObject element) return;
            while (element is System.Windows.Media.Visual && element is not Slider)
                element = System.Windows.Media.VisualTreeHelper.GetParent(element);

            if (element is Slider { IsEnabled: true } slider)
            {
                slider.SetCurrentValue(Slider.ValueProperty, slider.Value + Math.Sign(e.Delta) * slider.SmallChange);
                e.Handled = true;
            }
        }
    }
}
