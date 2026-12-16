using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Logos;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IPresentationService presentation;
    private readonly Action<string> report;
    private readonly Func<string> readClipboard;
    private static readonly Assembly Product = typeof(MainViewModel).Assembly;

    public string ProductName => Product.GetName().Name!;
    public string ProductVersion => Product.GetName().Version!.ToString(3);
    public string ProductCopyright => Product.GetCustomAttribute<AssemblyCopyrightAttribute>()!.Copyright;
    public AppSettings Settings { get; }
    [ObservableProperty] public partial string TextString { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DrawCommand))]
    public partial bool IsTextDisplay { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DrawCommand))]
    [NotifyCanExecuteChangedFor(nameof(ToggleDisplayCommand))]
    public partial bool IsDrawing { get; private set; }

    public MainViewModel(AppSettings settings, IPresentationService presentation, Action<string> report,
        Func<string> readClipboard)
    {
        Settings = settings;
        this.presentation = presentation;
        this.report = report;
        this.readClipboard = readClipboard;
        presentation.Dismissed += () => { IsTextDisplay = false; IsDrawing = false; };
    }

    public bool HandleClipboard(string input)
    {
        if (!Settings.AutoDetect || IsDrawing || !TrySetReference(input)) return false;
        ShowText();
        return IsTextDisplay && Settings.ClearClipboard;
    }

    private bool TrySetReference(string input)
    {
        if (!BibleParser.TryFormat(input, Settings.CECompare, Settings.ShowVerse, out var text)) return false;
        TextString = text;
        return true;
    }

    [RelayCommand]
    private void Paste()
    {
        if (!TrySetReference(readClipboard())) report("剪貼簿中沒有可辨識的 theWord 經節。");
    }

    private bool CanToggleDisplay() => !IsDrawing;

    [RelayCommand(CanExecute = nameof(CanToggleDisplay))]
    private void ToggleDisplay()
    {
        if (IsTextDisplay) presentation.Dismiss();
        else ShowText();
    }

    [RelayCommand]
    private void ShowText()
    {
        if (IsTextDisplay || IsDrawing) return;
        try
        {
            presentation.ShowText(this);
            IsTextDisplay = true;
        }
        catch (Exception e) when (IsDisplayError(e))
        {
            report("無法顯示文字。\n" + e.Message);
        }
    }

    private bool CanDraw() => !IsTextDisplay && !IsDrawing;

    [RelayCommand(CanExecute = nameof(CanDraw))]
    private async Task DrawAsync()
    {
        IsDrawing = true;
        try { await presentation.StartDrawingAsync(Settings); }
        catch (Exception e) when (IsDisplayError(e))
        {
            IsDrawing = false;
            report("無法開始繪圖。\n" + e.Message);
        }
    }

    private static bool IsDisplayError(Exception e) =>
        e is ExternalException or InvalidOperationException or UnauthorizedAccessException or ArgumentException;
}
