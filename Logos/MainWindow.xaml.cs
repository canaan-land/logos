using CommunityToolkit.Mvvm.Input;
using NHotkey.Wpf;
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using WK.Libraries.SharpClipboardNS;

namespace Logos
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow
    {
        public static string ProductName => Application.ResourceAssembly.GetName().Name;
        public static string ProductVersion => Application.ResourceAssembly.GetName().Version.ToString(3);
        public static string ProductCopyright => Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyCopyrightAttribute>().Copyright;
        private readonly DisplayData displayData = new();
        private readonly SharpClipboard clipboard = new();
        private readonly string strJsonPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LOGOS.json");

        public DisplayData MainDisplayData => displayData;

        public MainWindow()
        {
            PasteCommand = new RelayCommand(PasteTheWord);
            DrawCommand = new RelayCommand(StartDraw);
            PreviewMouseWheel += Slider_MouseWheel;
            InitializeComponent();

            if (File.Exists(strJsonPath))
            {
                string strJson = File.ReadAllText(strJsonPath);
                Parameters sParams = JsonSerializer.Deserialize<Parameters>(strJson);
                MainDisplayData.Params = sParams;
            }

            ApplyTheme();
            MenuList.SelectedIndex = 0;

            clipboard.ClipboardChanged += ClipboardChanged;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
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
            var list = sender as ListBox;

            ContentArea.Content =
                list.SelectedIndex switch
                {
                    0 => new TextContent() { DataContext = this },
                    1 => new DrawContent() { DataContext = this },
                    2 => new SettingsContent() { DataContext = this },
                    3 => new AboutContent() { DataContext = this },
                    _ => null
                };
        }

        public string SelectedTheme
        {
            get => MainDisplayData.Params.Theme;
            set
            {
                if (value is not ("System" or "Light" or "Dark") || value == SelectedTheme)
                    return;

                MainDisplayData.Params.Theme = value;
                ApplyTheme();
                SaveSettings();
            }
        }

        private void ApplyTheme()
        {
            // WPF still marks the programmatic ThemeMode API as experimental.
#pragma warning disable WPF0001
            ThemeMode = SelectedTheme switch
            {
                "Light" => ThemeMode.Light,
                "Dark" => ThemeMode.Dark,
                _ => ThemeMode.System
            };
#pragma warning restore WPF0001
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

        private DisplayWindow displayWindow;
        public void Display()
        {
            if (displayWindow is null)
            {
                displayWindow = new DisplayWindow()
                {
                    DataContext = this
                };
                displayWindow.Show();
            }
            HotkeyManager.Current.AddOrReplace("TextEscape", Key.Escape, ModifierKeys.None, (o, e) => MainDisplayData.IsTextDisplay = false);
        }

        public void Undisplay()
        {
            HotkeyManager.Current.Remove("TextEscape");
            displayWindow?.Close();
            displayWindow = null;
        }

        public ICommand PasteCommand { get; }

        private void PasteTheWord()
        {
            do
            {
                if (!Clipboard.ContainsText())
                {
                    ShowDialog("不正確的剪貼簿內容型別");
                    break;
                }

                string strText = Clipboard.GetText();
                if (!Bible.Parse(ref strText, MainDisplayData))
                {
                    ShowDialog("theWord章節格式錯誤");
                    break;
                }

                MainDisplayData.TextString = strText;
            } while (false);
        }

        public ICommand DrawCommand { get; }

        private DrawWindow drawWindow;
        private void StartDraw()
        {
            WindowState = WindowState.Minimized;
            Thread.Sleep(500);
            if (drawWindow is null)
            {
                drawWindow = new DrawWindow()
                {
                    DataContext = this
                };
                drawWindow.Show();
            }
            HotkeyManager.Current.AddOrReplace("DrawEscape", Key.Escape, ModifierKeys.None, (o, e) => StopDraw());
        }

        public void StopDraw()
        {
            HotkeyManager.Current.Remove("DrawEscape");
            drawWindow?.Close();
            drawWindow = null;
            WindowState = WindowState.Normal;
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Undisplay();
            StopDraw();
            SaveSettings();
        }

        private void SaveSettings()
        {
            string strJson = JsonSerializer.Serialize(MainDisplayData.Params);
            File.WriteAllText(strJsonPath, strJson);
        }

        private void ClipboardChanged(object sender, SharpClipboard.ClipboardChangedEventArgs e)
        {
            if (MainDisplayData.AutoDetect && e.ContentType.Equals(SharpClipboard.ContentTypes.Text))
            {
                string strText = clipboard.ClipboardText;
                if (Bible.Parse(ref strText, MainDisplayData))
                {
                    if (!string.Equals(MainDisplayData.TextString, strText))
                    {
                        MainDisplayData.TextString = strText;
                    }
                    if (!MainDisplayData.IsTextDisplay)
                    {
                        MainDisplayData.IsTextDisplay = true;
                    }
                    Clipboard.Clear();
                }
            }
        }

        private void ShowDialog(string text)
        {
            MessageBox.Show(this, text, ProductName, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
