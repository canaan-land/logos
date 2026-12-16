using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Logos;

public partial class TextContent : UserControl
{
    public TextContent() => InitializeComponent();

    private void TextContent_Loaded(object sender, RoutedEventArgs e) => StringTextBox.Focus();

    private void FontSize_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        var box = (ComboBox)sender;
        if (box.IsKeyboardFocusWithin) return;
        var binding = box.GetBindingExpression(ComboBox.TextProperty);
        binding?.UpdateSource();
        binding?.UpdateTarget();
    }
}
