using System.Diagnostics;
using System.Text;

namespace Jumpscare.Tests;

public class CalendarFeedTests
{
    /// <summary>A Wednesday, 09:00 in Copenhagen.</summary>
    private static readonly DateTimeOffset Now = new(2027, 1, 13, 8, 0, 0, TimeSpan.Zero);
    private static readonly Uri GoogleLink =
        new("https://calendar.google.com/calendar/ical/sam%40example.com/private-0123/basic.ics");

    private static CalendarFeed Parse(string events, Uri? link = null) =>
        CalendarFeed.Parse(
            $"BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//Test//EN\r\nX-WR-CALNAME:Work\r\n{Lines(events)}END:VCALENDAR\r\n",
            link ?? GoogleLink, Now);

    private static string Event(string lines) => $"BEGIN:VEVENT\n{lines}\nEND:VEVENT\n";

    private static string Lines(string text) => text.ReplaceLineEndings("\r\n");

    private static string[] Starts(CalendarFeed feed) =>
        [.. feed.Meetings.Select(meeting => $"{meeting.Title} {meeting.Id.Start.UtcDateTime:dd HH':'mm}")];

    [Fact]
    public void ReadsAGoogleEvent()
    {
        var feed = Parse(Event("""
            DTSTART:20270113T090000Z
            DTEND:20270113T093000Z
            UID:a@google.com
            SUMMARY:Planning\, part 2
            X-GOOGLE-CONFERENCE:https://meet.google.com/abc-defg-hij
            STATUS:CONFIRMED
            """));
        var meeting = Assert.Single(feed.Meetings);
        Assert.Equal("Work", feed.Name);
        Assert.Equal("Planning, part 2", meeting.Title);
        Assert.Equal(new DateTimeOffset(2027, 1, 13, 9, 0, 0, TimeSpan.Zero), meeting.Id.Start);
        Assert.Equal("https://meet.google.com/abc-defg-hij", meeting.Link?.OriginalString);
    }

    [Fact]
    public void FindsALinkSplitOverTwoLinesOfTheDescription() =>
        Assert.Equal(
            "https://acme.zoom.us/j/123456789?pwd=abc",
            Assert.Single(Parse(Event("""
                DTSTART:20270113T090000Z
                UID:a
                SUMMARY:Call
                DESCRIPTION:Hi\nJoin here: https://acme.zoom.us/j/1234
                 56789?pwd=abc\nBye
                """)).Meetings).Link?.OriginalString);

    [Fact]
    public void RepeatsInItsOwnTimeZoneAcrossDaylightSaving() =>
        // 10:00 in Copenhagen in July, when the series began, is 09:00 UTC in January.
        Assert.Equal(["Standup 12 09:00", "Standup 13 09:00", "Standup 14 09:00"], Starts(Parse(Event("""
            DTSTART;TZID=Europe/Copenhagen:20260701T100000
            DTEND;TZID=Europe/Copenhagen:20260701T101500
            RRULE:FREQ=DAILY
            UID:a
            SUMMARY:Standup
            """))));

    [Fact]
    public void ReadsOutlooksWindowsTimeZones() =>
        Assert.Equal(["Standup 13 09:00"], Starts(Parse(Event("""
            DTSTART;TZID=Romance Standard Time:20260701T100000
            RRULE:FREQ=WEEKLY;BYDAY=WE
            UID:a
            SUMMARY:Standup
            """))));

    [Fact]
    public void FollowsMovedAndDeletedOccurrences() =>
        Assert.Equal(["Standup 13 13:00", "Standup 14 09:00"], Starts(Parse(Event("""
            DTSTART;TZID=Europe/Copenhagen:20270104T100000
            RRULE:FREQ=DAILY
            EXDATE;TZID=Europe/Copenhagen:20270112T100000
            UID:a
            SUMMARY:Standup
            """) + Event("""
            DTSTART;TZID=Europe/Copenhagen:20270113T140000
            RECURRENCE-ID;TZID=Europe/Copenhagen:20270113T100000
            UID:a
            SUMMARY:Standup
            """))));

    [Fact]
    public void FollowsAnOccurrenceMovedInFromAnotherWeek() =>
        Assert.Equal(["Review 13 12:00"], Starts(Parse(Event("""
            DTSTART:20270104T100000Z
            RRULE:FREQ=WEEKLY
            UID:a
            SUMMARY:Review
            """) + Event("""
            DTSTART:20270113T120000Z
            RECURRENCE-ID:20270125T100000Z
            UID:a
            SUMMARY:Review
            """))));

    [Fact]
    public void SkipsACancelledOccurrence() =>
        Assert.Equal(["Standup 12 09:00", "Standup 14 09:00"], Starts(Parse(Event("""
            DTSTART:20270104T090000Z
            RRULE:FREQ=DAILY
            UID:a
            SUMMARY:Standup
            """) + Event("""
            DTSTART:20270113T090000Z
            RECURRENCE-ID:20270113T090000Z
            STATUS:CANCELLED
            UID:a
            SUMMARY:Standup
            """))));

    [Theory]
    [InlineData("DTSTART;VALUE=DATE:20270113")]
    [InlineData("DTSTART;VALUE=DATE:20270101\nRRULE:FREQ=DAILY")]
    [InlineData("DTSTART:20270113T090000Z\nSTATUS:CANCELLED")]
    [InlineData("DTSTART:20270113T090000Z\nATTENDEE;PARTSTAT=DECLINED;CN=Sam:mailto:Sam@example.com")]
    [InlineData("DTSTART:20270201T090000Z")]
    [InlineData("DTSTART:20260201T090000Z")]
    public void SkipsWhatIsNotAMeetingToday(string lines)
    {
        var feed = Parse(Event($"{lines}\nUID:a\nSUMMARY:No"));
        Assert.Empty(feed.Meetings);
        Assert.Empty(feed.Unreadable);
    }

    [Fact]
    public void KeepsAMeetingSomeoneElseDeclined() =>
        Assert.Single(Parse(Event("""
            DTSTART:20270113T090000Z
            ATTENDEE;PARTSTAT=ACCEPTED:mailto:sam@example.com
            ATTENDEE;PARTSTAT=DECLINED:mailto:kim@example.com
            UID:a
            SUMMARY:Planning
            """)).Meetings);

    [Fact]
    public void ReadsATimeWithoutAZoneAsLocal() =>
        Assert.Equal(
            new DateTimeOffset(new DateTime(2027, 1, 13, 12, 0, 0, DateTimeKind.Local)),
            Assert.Single(Parse(Event("DTSTART:20270113T120000\nUID:a\nSUMMARY:Lunch")).Meetings).Id.Start);

    [Fact]
    public void AnEventItCannotReadDoesNotHideTheOthers()
    {
        var feed = Parse(
            Event("DTSTART;TZID=Nowhere/Special:20270113T090000\nUID:a\nSUMMARY:Odd")
            + Event("DTSTART:20270113T100000Z\nUID:b\nSUMMARY:Planning"));
        Assert.Equal(["Planning 13 10:00"], Starts(feed));
        Assert.Equal(["Odd"], feed.Unreadable);
    }

    [Fact]
    public void ReadsYearsOfHistoryQuickly()
    {
        var events = new StringBuilder();
        for (var i = 0; i < 10_000; i++)
        {
            var start = Now.UtcDateTime.AddDays(-i / 5.0);
            var repeats = i % 20 == 0 ? "\nRRULE:FREQ=WEEKLY" : "";
            events.Append(Event($"DTSTART:{start:yyyyMMdd'T'HHmmss'Z'}\nDTEND:{start.AddHours(1):yyyyMMdd'T'HHmmss'Z'}{repeats}\nUID:{i}\nSUMMARY:Event {i}"));
        }
        var watch = Stopwatch.StartNew();
        Assert.NotEmpty(Parse(events.ToString()).Meetings);
        Assert.InRange(watch.Elapsed.TotalSeconds, 0, 10);
        TestContext.Current.SendDiagnosticMessage($"10,000 events: {watch.Elapsed.TotalSeconds:0.0} s");
    }

    [Theory]
    [InlineData("")]
    [InlineData("<!doctype html><title>Sign in</title>")]
    [InlineData("BEGIN:VCALENDAR\r\nBEGIN:VEVENT\r\nDTSTART:never")]
    public void RefusesWhatIsNotACalendar(string text) =>
        Assert.Throws<FormatException>(() => CalendarFeed.Parse(text, GoogleLink, Now));

    [Theory]
    [InlineData(" https://calendar.google.com/calendar/ical/a/private-1/basic.ics\n", "https://calendar.google.com/calendar/ical/a/private-1/basic.ics")]
    [InlineData("webcal://outlook.office365.com/owa/calendar/x/calendar.ics", "https://outlook.office365.com/owa/calendar/x/calendar.ics")]
    [InlineData("http://calendar.example.com/basic.ics", null)]
    [InlineData("sam@example.com", null)]
    [InlineData("file:///C:/calendar.ics", null)]
    [InlineData("", null)]
    public void AcceptsOnlySafeLinks(string text, string? link) =>
        Assert.Equal(link, CalendarFeed.ParseLink(text)?.AbsoluteUri);
}
