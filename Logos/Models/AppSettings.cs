using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace Logos
{
    public enum AppTheme { System, Light, Dark }

    public partial class AppSettings : ObservableObject
    {
        public const double MinimumFontSize = 8;
        public const double MaximumFontSize = 1024;

        [ObservableProperty] public partial AppTheme Theme { get; set; }
        [ObservableProperty] public partial bool ClearClipboard { get; set; }
        [ObservableProperty] public partial string Monitor { get; set; } = "";
        [ObservableProperty] public partial string Font { get; set; } = "微軟正黑體";
        public double FontSize
        {
            get;
            set => SetProperty(ref field, double.IsFinite(value)
                ? Math.Clamp(value, MinimumFontSize, MaximumFontSize) : 96);
        } = 96;

        [ObservableProperty] public partial bool FontBold { get; set; } = true;
        [ObservableProperty] public partial bool FontItalic { get; set; }
        [ObservableProperty] public partial bool FontUnderline { get; set; }
        [ObservableProperty] public partial string FontColor { get; set; } = "Red";
        [ObservableProperty] public partial bool Outline { get; set; } = true;
        [ObservableProperty] public partial string OutlineColor { get; set; } = "White";
        [ObservableProperty] public partial double OutlineWidth { get; set; } = 5;
        [ObservableProperty] public partial bool AutoDetect { get; set; } = true;
        [ObservableProperty] public partial bool CECompare { get; set; } = true;
        [ObservableProperty] public partial bool ShowVerse { get; set; }
        [ObservableProperty] public partial string PenColor { get; set; } = "Red";
        [ObservableProperty] public partial int PenWidth { get; set; } = 5;
    }
}
