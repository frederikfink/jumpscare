namespace Jumpscare;

/// <summary>Meetings with the same start, shown together.</summary>
public sealed record Splash(DateTimeOffset Start, IReadOnlyList<Meeting> Meetings)
{
    /// <summary>
    /// How long an unanswered splash stays up, counted from the meeting's start or from
    /// the end of a snooze that ran past it.
    /// </summary>
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);

    /// <summary>What belongs on screen at <paramref name="now"/>, or null. Every timing rule lives here.</summary>
    public static Splash? Due(
        IEnumerable<Meeting> meetings, int leadMinutes,
        IReadOnlyDictionary<MeetingId, DateTimeOffset> hiddenUntil, DateTimeOffset now)
    {
        var due = meetings.Where(meeting =>
        {
            var start = meeting.Id.Start;
            var hidden = hiddenUntil.GetValueOrDefault(meeting.Id, DateTimeOffset.MinValue);
            // Compared this way round, since adding to a dismissed meeting's date would overflow.
            return Later(start.AddMinutes(-leadMinutes), hidden) <= now && now - Later(start, hidden) < Grace;
        }).ToList();
        if (due.Count == 0) return null;
        var first = due.Min(meeting => meeting.Id.Start);
        return new Splash(
            first,
            [.. due.Where(meeting => meeting.Id.Start == first).OrderBy(meeting => meeting.Title, StringComparer.Ordinal)]);
    }

    /// <summary>
    /// Whether the app can restart without anyone noticing. A restart forgets snoozes and
    /// dismissals, so no meeting may be near, even one that was already dealt with.
    /// </summary>
    public static bool IsQuiet(
        IEnumerable<Meeting> meetings, int leadMinutes,
        IReadOnlyDictionary<MeetingId, DateTimeOffset> hiddenUntil, DateTimeOffset now) =>
        meetings.All(meeting =>
        {
            var start = meeting.Id.Start;
            var hidden = hiddenUntil.GetValueOrDefault(meeting.Id, DateTimeOffset.MinValue);
            var snoozeEnd = hidden == DateTimeOffset.MaxValue ? DateTimeOffset.MinValue : hidden;
            var timeToRestart = TimeSpan.FromMinutes(1);
            return now < start.AddMinutes(-leadMinutes) - timeToRestart || now - Later(start, snoozeEnd) >= Grace;
        });

    public string Countdown(DateTimeOffset now)
    {
        var seconds = (int)Math.Ceiling((Start - now).TotalSeconds);
        if (seconds > 0) return $"in {seconds / 60}:{seconds % 60:00}";
        var minutes = -seconds / 60;
        return minutes == 0 ? "now" : $"started {minutes} min ago";
    }

    /// <summary>Records compare lists by reference, but the same meetings are the same splash.</summary>
    public bool Equals(Splash? other) =>
        other is not null && Start == other.Start && Meetings.SequenceEqual(other.Meetings);

    public override int GetHashCode() => Start.GetHashCode();

    private static DateTimeOffset Later(DateTimeOffset one, DateTimeOffset other) => one > other ? one : other;
}
