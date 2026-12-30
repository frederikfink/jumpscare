using System.Windows;
using System.Windows.Controls;

namespace Jumpscare;

/// <summary>Where someone pastes the private link of a calendar, with how to find it.</summary>
public partial class CalendarLinkBox : UserControl
{
    public CalendarStore? Calendars { get; set; }

    public CalendarLinkBox() => InitializeComponent();

    private async void Add(object sender, RoutedEventArgs e)
    {
        AddButton.IsEnabled = false;
        var problem = await Calendars!.Add(LinkBox.Text);
        AddButton.IsEnabled = true;
        if (problem is null)
        {
            LinkBox.Clear();
            return;
        }
        ProblemText.Text = problem;
        ProblemText.Visibility = Visibility.Visible;
    }

    private void ClearProblem(object sender, TextChangedEventArgs e) => ProblemText.Visibility = Visibility.Collapsed;

    private void OpenGoogle(object sender, RoutedEventArgs e) =>
        MeetingOpener.OpenPage(new Uri("https://calendar.google.com/calendar/r/settings"));
}
