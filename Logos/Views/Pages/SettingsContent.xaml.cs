using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Screen = System.Windows.Forms.Screen;

namespace Logos;

public partial class SettingsContent : UserControl
{
    private bool refreshing;

    public SettingsContent()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => RefreshMonitors();
        MonitorList.DropDownOpened += (_, _) => RefreshMonitors();
    }

    private void RefreshMonitors()
    {
        if (DataContext is not MainViewModel model) return;
        refreshing = true;
        var monitors = new List<MonitorChoice> { new("", "主要顯示器") };
        foreach (var screen in Screen.AllScreens)
            monitors.Add(new(screen.DeviceName,
                $"顯示器 {monitors.Count}（{screen.Bounds.Width} × {screen.Bounds.Height}）"));
        MonitorList.ItemsSource = monitors;
        MonitorList.SelectedValue = model.Settings.Monitor;
        if (MonitorList.SelectedIndex < 0) MonitorList.SelectedIndex = 0;
        refreshing = false;
    }

    private void MonitorChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing && MonitorList.SelectedItem is MonitorChoice monitor)
            ((MainViewModel)DataContext).Settings.Monitor = monitor.Id;
    }
}
