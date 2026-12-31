using System.Diagnostics;
using System.Text;

namespace Jumpscare.Tests;

public class CalendarFeedTests
{
    /// <summary>A Wednesday, 09:00 in Copenhagen.</summary>
    private static readonly DateTimeOffset Now = new(2027, 1, 13, 8, 0, 0, TimeSpan.Zero);
    private static readonly Uri GoogleLink =
        new("https://calendar.google.com/calendar/ical/sam%40example.com/private-0123/basic.ics");

    private static CalendarFeed Parse(string events, Uri? link = null, DateTimeOffset? now = null) =>
        CalendarFeed.Parse(
            $"BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//Test//EN\r\nX-WR-CALNAME:Work\r\n{Lines(events)}END:VCALENDAR\r\n",
            link ?? GoogleLink, now ?? Now);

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

    [Theory]
    [InlineData("DTSTART;TZID=Europe/Copenhagen:20260701T100000", "99991231T235959Z")]
    [InlineData("DTSTART:20260701T090000Z", "99991231T235959Z")]
    [InlineData("DTSTART:20260701T090000Z", "99991231")]
    public void ReadsASeriesThatEndsInTheYear9999(string start, string until) =>
        Assert.Equal(["Standup 12 09:00", "Standup 13 09:00", "Standup 14 09:00"], Starts(Parse(
            Event($"{start}\nRRULE:FREQ=DAILY;UNTIL={until}\nUID:a\nSUMMARY:Standup"))));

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
    public void FollowsAMoveThatNamesTheOldTimeInUtc() =>
        Assert.Equal(["Standup 12 09:00", "Standup 13 13:00", "Standup 14 09:00"], Starts(Parse(Event("""
            DTSTART;TZID=Europe/Copenhagen:20270104T100000
            RRULE:FREQ=DAILY
            UID:a
            SUMMARY:Standup
            """) + Event("""
            DTSTART:20270113T130000Z
            RECURRENCE-ID:20270113T090000Z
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

    [Theory]
    [InlineData("TZID=\"tzone://Microsoft/Utc\"")]
    [InlineData("TZID=tzone://Microsoft/Utc")]
    public void ReadsOutlooksNameForUtc(string zone) =>
        Assert.Equal(["Planning 13 09:00"], Starts(Parse(Event($"DTSTART;{zone}:20270113T090000\nUID:a\nSUMMARY:Planning"))));

    /// <summary>Copenhagen's rules under a name of its own, as Outlook writes them.</summary>
    private const string OwnZone = """
        BEGIN:VTIMEZONE
        TZID:Customized Time Zone
        BEGIN:STANDARD
        DTSTART:16010101T030000
        TZOFFSETFROM:+0200
        TZOFFSETTO:+0100
        RRULE:FREQ=YEARLY;BYDAY=-1SU;BYMONTH=10
        END:STANDARD
        BEGIN:DAYLIGHT
        DTSTART:16010101T020000
        TZOFFSETFROM:+0100
        TZOFFSETTO:+0200
        RRULE:FREQ=YEARLY;BYDAY=-1SU;BYMONTH=3
        END:DAYLIGHT
        END:VTIMEZONE

        """;

    private const string OwnStandup = "DTSTART;TZID=Customized Time Zone:20260701T100000\nUID:a\nSUMMARY:Standup\n";

    [Theory]
    [InlineData("RRULE:FREQ=DAILY", "12 09:00", "13 09:00", "14 09:00")]
    // The end is the very start of the last one.
    [InlineData("RRULE:FREQ=DAILY;UNTIL=20270113T090000Z", "12 09:00", "13 09:00")]
    [InlineData("RRULE:FREQ=DAILY;UNTIL=99991231T235959Z", "12 09:00", "13 09:00", "14 09:00")]
    [InlineData("RRULE:FREQ=DAILY\nEXDATE:20270113T090000Z", "12 09:00", "14 09:00")]
    [InlineData("RRULE:FREQ=DAILY\nEXDATE;TZID=Customized Time Zone:20270113T100000", "12 09:00", "14 09:00")]
    public void ReadsAZoneOnlyTheFileKnows(string rule, params string[] expected) =>
        Assert.Equal(expected.Select(time => $"Standup {time}"), Starts(Parse(OwnZone + Event(OwnStandup + rule))));

    [Theory]
    [InlineData("RECURRENCE-ID:20270113T090000Z\nDTSTART:20270113T110000Z")]
    [InlineData("RECURRENCE-ID;TZID=Customized Time Zone:20270113T100000\nDTSTART;TZID=America/New_York:20270113T060000")]
    public void FollowsAMoveOutOfAZoneOnlyTheFileKnows(string moved) =>
        Assert.Equal(["Standup 12 09:00", "Standup 13 11:00", "Standup 14 09:00"], Starts(Parse(
            OwnZone + Event(OwnStandup + "RRULE:FREQ=DAILY") + Event($"{moved}\nUID:a\nSUMMARY:Standup"))));

    [Theory]
    [InlineData("DTSTART:20260701T090000Z", "RECURRENCE-ID:20270113T090000Z")]
    [InlineData("DTSTART;TZID=tzone://Microsoft/Utc:20260701T090000", "RECURRENCE-ID:20270113T090000Z")]
    [InlineData("DTSTART;TZID=Europe/Copenhagen:20260701T100000", "RECURRENCE-ID;TZID=Europe/Copenhagen:20270113T100000")]
    public void FollowsAMoveIntoAZoneOnlyTheFileKnows(string start, string original) =>
        Assert.Equal(["Standup 12 09:00", "Standup 13 14:00", "Standup 14 09:00"], Starts(Parse(
            OwnZone
            + Event($"{start}\nRRULE:FREQ=DAILY\nUID:a\nSUMMARY:Standup")
            + Event($"DTSTART;TZID=Customized Time Zone:20270113T150000\n{original}\nUID:a\nSUMMARY:Standup"))));

    [Fact]
    public void FollowsAnAllDayEventThatGetsATime() =>
        Assert.Equal(["Conference 13 14:00"], Starts(Parse(
            OwnZone
            + Event("DTSTART;VALUE=DATE:20270104\nRRULE:FREQ=DAILY\nUID:a\nSUMMARY:Conference")
            + Event("DTSTART;TZID=Customized Time Zone:20270113T150000\nRECURRENCE-ID;VALUE=DATE:20270113\nUID:a\nSUMMARY:Conference"))));

    [Fact]
    public void FollowsSummerTimeInAZoneOnlyTheFileKnows() =>
        Assert.Equal(["Standup 06 08:00", "Standup 07 08:00", "Standup 08 08:00"], Starts(Parse(
            OwnZone + Event(OwnStandup + "RRULE:FREQ=DAILY"), now: new DateTimeOffset(2027, 7, 7, 0, 0, 0, TimeSpan.Zero).AddHours(8))));

    /// <summary>Or a dismissed splash would come back at the next refresh.</summary>
    [Fact]
    public void AnEventWithoutAnIdStaysTheSame()
    {
        var text = Event("DTSTART:20270113T090000Z\nSUMMARY:Planning");
        Assert.Equal(Assert.Single(Parse(text).Meetings).Id, Assert.Single(Parse(text).Meetings).Id);
    }

    [Fact]
    public void TrustsTheFileOverOldRules() =>
        // As if Copenhagen stayed on summer time, like Vancouver has since 2026.
        Assert.Equal(["Planning 12 08:00", "Planning 13 08:00"], Starts(Parse("""
            BEGIN:VTIMEZONE
            TZID:Europe/Copenhagen
            BEGIN:STANDARD
            TZOFFSETFROM:+0200
            TZOFFSETTO:+0200
            DTSTART:19700101T000000
            END:STANDARD
            END:VTIMEZONE

            """ + Event("DTSTART;TZID=Europe/Copenhagen:20270112T100000\nRRULE:FREQ=DAILY;UNTIL=20270113T080000Z\nUID:a\nSUMMARY:Planning"))));

    [Fact]
    public void DoesNotTrustRulesThatStoppedYearsAgo() =>
        Assert.Equal(["Planning 13 09:00"], Starts(Parse("""
            BEGIN:VTIMEZONE
            TZID:Europe/Copenhagen
            BEGIN:STANDARD
            DTSTART:20181028T030000
            TZOFFSETFROM:+0200
            TZOFFSETTO:+0100
            RDATE:20191027T030000
            END:STANDARD
            BEGIN:DAYLIGHT
            DTSTART:20190331T020000
            TZOFFSETFROM:+0100
            TZOFFSETTO:+0200
            RDATE:20200329T020000
            END:DAYLIGHT
            END:VTIMEZONE

            """ + Event("DTSTART;TZID=Europe/Copenhagen:20270113T100000\nUID:a\nSUMMARY:Planning"))));

    [Fact]
    public void ReadsACalendarWithGooglesYearZero() =>
        Assert.Equal(["Planning 13 09:00"], Starts(Parse(
            Event("DTSTART:20140113T090000Z\nCREATED:00001231T000000Z\nUID:a\nSUMMARY:Old")
            + Event("DTSTART:20270113T090000Z\nCREATED:00001231T000000Z\nUID:b\nSUMMARY:Planning"))));

    [Fact]
    public void ReadsAnEventWithAnAlarm() =>
        Assert.Equal(["Planning 13 09:00"], Starts(Parse(Event("""
            DTSTART:20270113T090000Z
            UID:a
            BEGIN:VALARM
            SUMMARY:Reminder
            TRIGGER:-PT10M
            END:VALARM
            SUMMARY:Planning
            """))));

    [Theory]
    [InlineData("DTSTART;TZID=Nowhere/Special:20270113T090000", true)]
    [InlineData("DTSTART;TZID=Nowhere/Special:20150113T090000\nRRULE:FREQ=WEEKLY", true)]
    [InlineData("SUMMARY:No start", true)]
    [InlineData("DTSTART;TZID=Nowhere/Special:20150113T090000", false)]
    [InlineData("DTSTART:20190101\nRRULE:", false)]
    [InlineData("DTSTART;TZID=Nowhere/Special:20150113T090000\nRRULE:FREQ=WEEKLY;UNTIL=20160101T000000Z", false)]
    public void WarnsOnlyAboutAMeetingItCouldMiss(string lines, bool isReported) =>
        Assert.Equal(isReported, Parse(Event($"{lines}\nUID:a")).Unreadable.Count == 1);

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
    [InlineData("BEGIN:VCALENDAR\r\nBEGIN:VEVENT\r\nDTSTART:20270113T0900")]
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
