namespace Jumpscare.Tests;

public class SplashTests
{
    private static readonly DateTimeOffset Ten = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
    private static readonly Dictionary<MeetingId, DateTimeOffset> Nothing = [];
    private static readonly Meeting Planning = MeetingCalled("Planning");

    private static Meeting MeetingCalled(string title, double at = 0) =>
        new(new MeetingId(title, Ten.AddSeconds(at)), title, null);

    private static string? Titles(
        Meeting[] meetings, double at, int lead = 1, Dictionary<MeetingId, DateTimeOffset>? hiddenUntil = null) =>
        Splash.Due(meetings, lead, hiddenUntil ?? Nothing, Ten.AddSeconds(at)) is { } splash
            ? string.Join(", ", splash.Meetings.Select(meeting => meeting.Title))
            : null;

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void AppearsAtTheLeadTime(int lead)
    {
        Assert.Null(Titles([Planning], -lead * 60 - 1, lead));
        Assert.Equal("Planning", Titles([Planning], -lead * 60, lead));
    }

    [Fact]
    public void StaysUpToFiveMinutesIntoTheMeeting()
    {
        Assert.Equal("Planning", Titles([Planning], 2 * 60));
        Assert.Null(Titles([Planning], 6 * 60));
    }

    [Fact]
    public void MeetingsStartingTogetherShareASplash() =>
        Assert.Equal("Dentist, Planning", Titles([Planning, MeetingCalled("Dentist")], 0));

    [Fact]
    public void TheEarlierMeetingShowsFirst()
    {
        var late = MeetingCalled("Review", at: 60);
        Assert.Equal("Planning", Titles([late, Planning], 30));
        Assert.Equal("Review", Titles([late, Planning], 30, hiddenUntil: new() { [Planning.Id] = DateTimeOffset.MaxValue }));
    }

    [Fact]
    public void SnoozedMeetingComesBack()
    {
        Dictionary<MeetingId, DateTimeOffset> snoozed = new() { [Planning.Id] = Ten.AddSeconds(60) };
        Assert.Null(Titles([Planning], 59, hiddenUntil: snoozed));
        Assert.Equal("Planning", Titles([Planning], 60, hiddenUntil: snoozed));
    }

    [Fact]
    public void SnoozeNearTheEndStillComesBack() =>
        Assert.Equal("Planning", Titles([Planning], 351, hiddenUntil: new() { [Planning.Id] = Ten.AddSeconds(350) }));

    [Fact]
    public void DismissedMeetingStaysAwayUntilItMoves()
    {
        Dictionary<MeetingId, DateTimeOffset> dismissed = new() { [Planning.Id] = DateTimeOffset.MaxValue };
        Assert.Null(Titles([Planning], 0, hiddenUntil: dismissed));
        Assert.Equal("Planning", Titles([MeetingCalled("Planning", at: 600)], 600, hiddenUntil: dismissed));
    }

    [Fact]
    public void TheSameMeetingsAreTheSameSplash() =>
        Assert.Equal(new Splash(Ten, [MeetingCalled("Planning")]), new Splash(Ten, [MeetingCalled("Planning")]));

    private static bool IsQuiet(double at, DateTimeOffset? hiddenUntil = null) =>
        Splash.IsQuiet(
            [Planning], 5, hiddenUntil is { } hidden ? new() { [Planning.Id] = hidden } : Nothing, Ten.AddSeconds(at));

    [Fact]
    public void NeverRestartsAroundAMeeting()
    {
        Assert.True(IsQuiet(-361));
        Assert.False(IsQuiet(-360));
        Assert.False(IsQuiet(299));
        Assert.True(IsQuiet(300));
    }

    [Fact]
    public void DismissingDoesNotMakeItQuiet()
    {
        Assert.False(IsQuiet(0, DateTimeOffset.MaxValue));
        Assert.True(IsQuiet(300, DateTimeOffset.MaxValue));
    }

    [Fact]
    public void WaitsForASnoozeToEnd()
    {
        Assert.False(IsQuiet(340, Ten.AddSeconds(350)));
        Assert.True(IsQuiet(650, Ten.AddSeconds(350)));
    }

    [Fact]
    public void IsQuietWithoutMeetings() => Assert.True(Splash.IsQuiet([], 1, Nothing, Ten));

    [Theory]
    [InlineData(-300, "in 5:00")]
    [InlineData(-58.4, "in 0:59")]
    [InlineData(-1, "in 0:01")]
    [InlineData(0, "now")]
    [InlineData(59, "now")]
    [InlineData(60, "started 1 min ago")]
    [InlineData(150, "started 2 min ago")]
    public void CountsDownThenUp(double at, string text) =>
        Assert.Equal(text, new Splash(Ten, []).Countdown(Ten.AddSeconds(at)));
}
