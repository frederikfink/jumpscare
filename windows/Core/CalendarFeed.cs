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
    /// <exception cref="FormatException">The text isn't a whole calendar.</exception>
    public static CalendarFeed Parse(string text, Uri link, DateTimeOffset now)
    {
        var file = new CalendarFile(text);
        var owner = Owner(link);
        var from = now.AddDays(-1);
        var to = now.AddDays(2);
        List<Meeting> meetings = [];
        List<string> unreadable = [];
        foreach (var series in file.Events.GroupBy(calendarEvent => calendarEvent.Uid ?? calendarEvent.Title))
        {
            try
            {
                meetings.AddRange(Expand(file, [.. series], owner, from, to));
            }
            catch (Exception)
            {
                // The library throws all kinds of exceptions. An event from long ago isn't missed.
                if (series.Any(calendarEvent => calendarEvent.MayFallBetween(from, to))) unreadable.Add(series.First().Title);
            }
        }
        return new CalendarFeed(file.Name, [.. meetings.OrderBy(meeting => meeting.Id.Start)], unreadable);
    }

    private static List<Meeting> Expand(
        CalendarFile file, List<EventText> series, string? owner, DateTimeOffset from, DateTimeOffset to)
    {
        var calendar = EventText.Load(series);
        if (calendar.Events.Count != series.Count || calendar.Events.Any(calendarEvent => calendarEvent.Start is null))
            throw new FormatException("An event doesn't say when it starts.");
        // One zone for the series, which its moved occurrences are written in too.
        var ownZone = series.Find(calendarEvent => calendarEvent.OwnZone is not null)?.OwnZone;
        return [.. calendar
            // A day early, since the library compares dates in the event's own time zone.
            .GetOccurrences<CalendarEvent>(new CalDateTime(from.UtcDateTime.AddDays(-1), "UTC"))
            .Select(occurrence => (
                Event: (CalendarEvent)occurrence.Source,
                Start: ToInstant(occurrence.Period.StartTime, file, ownZone),
                IsAllDay: !occurrence.Period.StartTime.HasTime))
            // Before any filter, since a series can go on forever.
            .TakeWhile(occurrence => occurrence.Start < to)
            .Where(occurrence => occurrence.Start >= from && !occurrence.IsAllDay && IsMeeting(occurrence.Event, owner))
            .Select(occurrence => ToMeeting(occurrence.Event, occurrence.Start))];
    }

    private static DateTimeOffset ToInstant(CalDateTime time, CalendarFile file, string? ownZone)
    {
        // The file's own rules first. Countries change theirs, and the library then has old ones.
        if (time.HasTime && (time.TzId ?? ownZone) is { } zone && file.ToInstant(time.Value, zone) is { } instant)
            return instant;
        if (!time.IsFloating) return new DateTimeOffset(time.AsUtc);
        if (ownZone is not null) throw new FormatException($"The zone {ownZone} doesn't say its offset.");
        // A time without a zone means that time wherever you are.
        return new DateTimeOffset(DateTime.SpecifyKind(time.Value, DateTimeKind.Local));
    }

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
        var title = string.IsNullOrWhiteSpace(calendarEvent.Summary) ? "Untitled" : calendarEvent.Summary;
        return new Meeting(new MeetingId(calendarEvent.Uid ?? title, start), title, Meeting.FindLink(string.Join('\n', places)));
    }

    /// <summary>Whose calendar it is, which Google puts in the link: /calendar/ical/{email}/private-…/basic.ics.</summary>
    private static string? Owner(Uri link)
    {
        var parts = link.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts is ["calendar", "ical", var email, ..] ? Uri.UnescapeDataString(email) : null;
    }
}
