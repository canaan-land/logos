using System;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Media;

namespace Logos;

public static class InstalledFonts
{
    private static readonly Lazy<string[]> Names = new(() =>
    {
        using var collection = new InstalledFontCollection();
        return collection.Families.Select(font =>
        {
            using (font) return font.Name;
        }).ToArray();
    });

    public static string[] GetList() => Names.Value;
}

public static class ColorHelper
{
    private static readonly string[] Names = typeof(Colors).GetProperties()
        .Where(p => p.PropertyType == typeof(Color)).Select(p => p.Name).ToArray();

    public static string[] GetList() => Names;
}
