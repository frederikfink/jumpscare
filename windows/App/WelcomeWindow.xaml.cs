using System.Windows;
using System.Windows.Media.Imaging;

namespace Jumpscare;

/// <summary>Shown until there is a calendar, to get someone from nothing to their first splash.</summary>
public partial class WelcomeWindow : Window
{
    private readonly Preferences preferences;
    private readonly Action showTestSplash;

    public WelcomeWindow(Preferences preferences, CalendarStore calendars, Action showTestSplash)
    {
        this.preferences = preferences;
        this.showTestSplash = showTestSplash;
        Theme.Apply(this);
        InitializeComponent();
        LinkBox.Calendars = calendars;
        // The largest, since an image only shows the first of an icon's sizes.
        Logo.Source = BitmapDecoder
            .Create(new Uri("pack://application:,,,/Jumpscare.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad)
            .Frames.MaxBy(frame => frame.PixelWidth);
        preferences.Changed += Refresh;
        Closed += (_, _) => preferences.Changed -= Refresh;
        Refresh();
    }

    private void Refresh()
    {
        var names = preferences.Calendars.Select(calendar => calendar.Name).ToList();
        CalendarMark.Text = names.Count > 0 ? "✓" : "1";
        CalendarText.Text = names.Count > 0
            ? $"Added: {string.Join(", ", names)}"
            : "It's like a password for reading your calendar. It stays on this PC.";
        LoginMark.Text = preferences.OpensAtLogin ? "✓" : "2";
        LoginButton.Visibility = preferences.OpensAtLogin ? Visibility.Collapsed : Visibility.Visible;
    }

    private void TurnOnLogin(object sender, RoutedEventArgs e) => preferences.OpensAtLogin = true;

    private void Test(object sender, RoutedEventArgs e) => showTestSplash();

    private void Done(object sender, RoutedEventArgs e) => Close();
}
