using System.Windows.Threading;

namespace Jumpscare;

/// <summary>Asks once a second what is due and presents it. Owns snoozes and dismissals.</summary>
public sealed class AlertScheduler
{
    private readonly CalendarStore calendars;
    private readonly Preferences preferences;
    private readonly SplashPresenter presenter;
    private readonly Dictionary<MeetingId, DateTimeOffset> hiddenUntil = [];
    private Meeting? testMeeting;

    public AlertScheduler(CalendarStore calendars, Preferences preferences)
    {
        this.calendars = calendars;
        this.preferences = preferences;
        presenter = new SplashPresenter(Handle);
        var timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => PresentWhatIsDue();
        timer.Start();
    }

    /// <summary>Whether restarting now would go unnoticed.</summary>
    public bool IsQuiet => Splash.IsQuiet(Meetings, preferences.LeadMinutes, hiddenUntil, DateTimeOffset.Now);

    private IEnumerable<Meeting> Meetings =>
        testMeeting is null ? calendars.Meetings : calendars.Meetings.Append(testMeeting);

    public void ShowTestSplash()
    {
        var start = DateTimeOffset.Now.AddMinutes(preferences.LeadMinutes);
        testMeeting = new Meeting(new MeetingId("test", start), "Test meeting", new Uri("https://meet.google.com/"));
        PresentWhatIsDue();
    }

    private void PresentWhatIsDue() =>
        presenter.Present(Splash.Due(Meetings, preferences.LeadMinutes, hiddenUntil, DateTimeOffset.Now));

    private void Handle(SplashAction action, Splash splash)
    {
        if (action is SplashAction.Join(var link)) MeetingOpener.Open(link);
        var hidden = action is SplashAction.Snooze ? DateTimeOffset.Now.AddMinutes(1) : DateTimeOffset.MaxValue;
        foreach (var meeting in splash.Meetings) hiddenUntil[meeting.Id] = hidden;
        PresentWhatIsDue();
    }
}
