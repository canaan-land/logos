using System.Windows;

namespace Logos;

internal static class ThemeService
{
    // WPF still marks the programmatic ThemeMode API as experimental.
#pragma warning disable WPF0001
    public static void Apply(Window window, AppTheme theme) =>
        window.ThemeMode = theme switch
        {
            AppTheme.Light => ThemeMode.Light,
            AppTheme.Dark => ThemeMode.Dark,
            _ => ThemeMode.System
        };
#pragma warning restore WPF0001
}
