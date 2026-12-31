using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace Jumpscare;

/// <summary>Follows light and dark mode, which Windows sets for apps and for the taskbar.</summary>
public static partial class Theme
{
    public static bool IsDark => IsOff("AppsUseLightTheme");
    public static bool IsTaskbarDark => IsOff("SystemUsesLightTheme");

    /// <summary>Gives a window its black and white, in the order the mode asks for.</summary>
    public static void Apply(Window window)
    {
        var (ink, paper) = IsDark ? (Colors.White, Colors.Black) : (Colors.Black, Colors.White);
        window.Resources["Ink"] = Brush(ink);
        window.Resources["Paper"] = Brush(paper);
        window.Resources["Soft"] = Brush(ink, 0.14);
        // What 60% ink comes to, but solid, since WPF draws see-through text too faint.
        window.Resources["Dim"] = Brush(IsDark ? Color.FromRgb(0x99, 0x99, 0x99) : Color.FromRgb(0x66, 0x66, 0x66));
        window.Resources["Cover"] = Brush(paper, 0.96);
        window.SourceInitialized += (_, _) =>
        {
            // Windows 10 before version 2004 doesn't know this, and keeps a light title bar.
            var isDark = IsDark ? 1 : 0;
            _ = DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, DarkTitleBar, ref isDark, sizeof(int));
        };
    }

    private static SolidColorBrush Brush(Color color, double opacity = 1)
    {
        var brush = new SolidColorBrush(color) { Opacity = opacity };
        brush.Freeze();
        return brush;
    }

    private static bool IsOff(string name) =>
        Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", name, 1) is 0;

    private const uint DarkTitleBar = 20;

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint window, uint attribute, ref int value, int size);
}

/// <summary>Half a button's height, for round ends whatever its size.</summary>
public sealed class HalfConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => (double)value / 2;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
