using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace Jumpscare;

/// <summary>Follows light and dark mode, which Windows sets for apps and for the taskbar.</summary>
public static class Theme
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
        window.Resources["Dim"] = Brush(ink, 0.6);
        window.Resources["Cover"] = Brush(paper, 0.9);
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
}
