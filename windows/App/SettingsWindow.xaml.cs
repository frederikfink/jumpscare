using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Jumpscare;

public partial class SettingsWindow : Window
{
    private readonly Preferences preferences;
    private readonly CalendarStore calendars;

    public SettingsWindow(Preferences preferences, CalendarStore calendars)
    {
        this.preferences = preferences;
        this.calendars = calendars;
        InitializeComponent();
        LinkBox.Calendars = calendars;
        VersionText.Text = $"Version {Updater.CurrentName}";
        var lead = preferences.LeadMinutes;
        (lead switch { 1 => OneMinute, 5 => FiveMinutes, _ => Custom }).IsChecked = true;
        Minutes.Text = $"{lead}";

        calendars.Changed += Refresh;
        preferences.Changed += Refresh;
        // Opening at login can change in Task Manager meanwhile.
        Activated += (_, _) => Refresh();
        Closed += (_, _) =>
        {
            calendars.Changed -= Refresh;
            preferences.Changed -= Refresh;
        };
        Refresh();
    }

    private void Refresh()
    {
        OpensAtLogin.IsChecked = preferences.OpensAtLogin;
        UpdatesAutomatically.IsChecked = preferences.UpdatesAutomatically;
        CalendarList.Children.Clear();
        foreach (var calendar in preferences.Calendars) CalendarList.Children.Add(Row(calendar));
    }

    private DockPanel Row(CalendarSource calendar)
    {
        var remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Top };
        AutomationProperties.SetName(remove, $"Remove {calendar.Name}");
        remove.Click += (_, _) =>
            preferences.SetCalendars(preferences.Calendars.Where(other => other.Link != calendar.Link));
        DockPanel.SetDock(remove, Dock.Right);

        var isIncluded = new CheckBox { Content = new TextBlock { Text = calendar.Name }, IsChecked = calendar.IsIncluded };
        AutomationProperties.SetName(isIncluded, calendar.Name);
        isIncluded.Click += (_, _) =>
            preferences.SetCalendars(preferences.Calendars.Select(other =>
                other.Link == calendar.Link ? other with { IsIncluded = isIncluded.IsChecked == true } : other));

        var details = new StackPanel { Children = { isIncluded } };
        if (calendars.Problem(calendar.Link) is { } problem)
            details.Children.Add(new TextBlock { Text = problem, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 12, 0) });
        return new DockPanel { Margin = new Thickness(0, 0, 0, 10), Children = { remove, details } };
    }

    private void ChooseLead(object sender, RoutedEventArgs e)
    {
        Minutes.Visibility = sender == Custom ? Visibility.Visible : Visibility.Collapsed;
        if (sender == OneMinute) preferences.LeadMinutes = 1;
        else if (sender == FiveMinutes) preferences.LeadMinutes = 5;
        Minutes.Text = $"{preferences.LeadMinutes}";
    }

    private void TypeMinutes(object sender, TextChangedEventArgs e)
    {
        if (Custom.IsChecked == true && int.TryParse(Minutes.Text, out var minutes) && minutes is >= 1 and <= 60)
            preferences.LeadMinutes = minutes;
    }

    /// <summary>Puts back the number in use when what was typed isn't one.</summary>
    private void ShowMinutes(object sender, RoutedEventArgs e) => Minutes.Text = $"{preferences.LeadMinutes}";

    private void ChangeOpensAtLogin(object sender, RoutedEventArgs e) =>
        preferences.OpensAtLogin = OpensAtLogin.IsChecked == true;

    private void ChangeUpdatesAutomatically(object sender, RoutedEventArgs e) =>
        preferences.UpdatesAutomatically = UpdatesAutomatically.IsChecked == true;
}
