using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;

namespace Jumpscare;

/// <summary>What a calendar's private iCal link returns, such as Google's "secret address".</summary>
/// <param name="Unreadable">Titles of events that couldn't be read, whose meetings would be missed.</param>
public sealed record CalendarFeed(string? Name, IReadOnlyList<Meeting> Meetings, IReadOnlyList<string> Unreadable)
{
    /// <summary>Text someone pasted as a calendar link, or null if it can't be one.</summary>
    public static Uri? ParseLink(string text)
    {
        text = text.Trim();
        if (text.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) text = $"https://{text[9..]}";
        // The link is as good as a password, so it never travels unencrypted.
        return Uri.TryCreate(text, UriKind.Absolute, out var link)
            && (link.Scheme == Uri.UriSchemeHttps || (link.Scheme == Uri.UriSchemeHttp && link.IsLoopback))
            ? link
            : null;
    }

    /// <summary>
    /// Timed meetings from the past day to the next two that are neither cancelled nor
    /// declined. Reaches back a day, so a snoozed meeting is still here when its snooze ends.
    /// </summary>
    /// <exception cref="FormatException">The text isn't a calendar.</exception>
    public static CalendarFeed Parse(string text, Uri link, DateTimeOffset now)
    {
        if (!text.TrimStart('﻿', ' ', '\r', '\n').StartsWith("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase))
            throw new FormatException("The link doesn't lead to a calendar.");
        Calendar calendar;
        try
        {
            calendar = Calendar.Load(text) ?? throw new FormatException("The calendar is empty.");
        }
        catch (Exception error) when (error is not FormatException)
        {
            throw new FormatException("The calendar can't be read.", error);
        }

        var owner = Owner(link);
        List<Meeting> meetings = [];
        List<string> unreadable = [];
        // One series at a time, so an event the library can't handle doesn't hide the others.
        foreach (var series in calendar.Events.GroupBy(calendarEvent => calendarEvent.Uid))
        {
            try
            {
                meetings.AddRange(Expand(series, owner, now.AddDays(-1), now.AddDays(2)));
            }
            catch (Exception)
            {
                unreadable.Add(Title(series.First()));
            }
        }
        return new CalendarFeed(
            calendar.Properties.Get<string>("X-WR-CALNAME"),
            [.. meetings.OrderBy(meeting => meeting.Id.Start)],
            unreadable);
    }

    private static List<Meeting> Expand(
        IEnumerable<CalendarEvent> series, string? owner, DateTimeOffset from, DateTimeOffset to)
    {
        // An occurrence that was moved or changed is an event of its own, which the library
        // only matches to its series inside a calendar.
        var calendar = new Calendar();
        calendar.Events.AddRange(series);
        return [.. calendar
            // A day early, since the library compares dates in the event's own time zone.
            .GetOccurrences<CalendarEvent>(new CalDateTime(from.UtcDateTime.AddDays(-1), "UTC"))
            .Select(occurrence => (
                Event: (CalendarEvent)occurrence.Source,
                Start: ToInstant(occurrence.Period.StartTime),
                IsAllDay: !occurrence.Period.StartTime.HasTime))
            // Before any filter, since a series can go on forever.
            .TakeWhile(occurrence => occurrence.Start < to)
            .Where(occurrence => occurrence.Start >= from && !occurrence.IsAllDay && IsMeeting(occurrence.Event, owner))
            .Select(occurrence => ToMeeting(occurrence.Event, occurrence.Start))];
    }

    /// <summary>A time without a zone means that time wherever you are.</summary>
    private static DateTimeOffset ToInstant(CalDateTime time) =>
        time.IsFloating
            ? new DateTimeOffset(DateTime.SpecifyKind(time.Value, DateTimeKind.Local))
            : new DateTimeOffset(time.AsUtc);

    private static bool IsMeeting(CalendarEvent calendarEvent, string? owner)
    {
        var isDeclined = owner is not null && calendarEvent.Attendees.Any(attendee =>
            string.Equals(attendee.ParticipationStatus, "DECLINED", StringComparison.OrdinalIgnoreCase)
            && string.Equals(attendee.Value?.ToString(), $"mailto:{owner}", StringComparison.OrdinalIgnoreCase));
        return !isDeclined && !string.Equals(calendarEvent.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase);
    }

    private static Meeting ToMeeting(CalendarEvent calendarEvent, DateTimeOffset start)
    {
        string?[] places =
        [
            calendarEvent.Url?.ToString(),
            calendarEvent.Properties.Get<string>("X-GOOGLE-CONFERENCE"),
            calendarEvent.Properties.Get<string>("X-MICROSOFT-SKYPETEAMSMEETINGURL"),
            calendarEvent.Location,
            calendarEvent.Description,
        ];
        var title = Title(calendarEvent);
        return new Meeting(new MeetingId(calendarEvent.Uid ?? title, start), title, Meeting.FindLink(string.Join('\n', places)));
    }

    private static string Title(CalendarEvent calendarEvent) =>
        string.IsNullOrWhiteSpace(calendarEvent.Summary) ? "Untitled" : calendarEvent.Summary;

    /// <summary>Whose calendar it is, which Google puts in the link: /calendar/ical/{email}/private-…/basic.ics.</summary>
    private static string? Owner(Uri link)
    {
        var parts = link.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts is ["calendar", "ical", var email, ..] ? Uri.UnescapeDataString(email) : null;
    }
}
