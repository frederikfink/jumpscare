using System.Text.RegularExpressions;
using Ical.Net.DataTypes;

namespace Jumpscare;

/// <summary>
/// An iCal file cut into its events, so that one the library can't read doesn't take the
/// others with it. Only the lines that matter are kept, since real calendars have mistakes
/// in the rest, such as Google's year zero in CREATED.
/// </summary>
internal sealed partial class CalendarFile
{
    private static readonly HashSet<string> KeptLines = new(StringComparer.OrdinalIgnoreCase)
    {
        "UID", "DTSTART", "DTEND", "DURATION", "RRULE", "RDATE", "EXDATE", "RECURRENCE-ID", "STATUS", "ATTENDEE",
        "SUMMARY", "LOCATION", "DESCRIPTION", "URL", "X-GOOGLE-CONFERENCE", "X-MICROSOFT-SKYPETEAMSMEETINGURL",
    };

    private readonly Dictionary<string, List<string>> zones = [];
    private readonly Dictionary<(string Zone, int Year), List<(DateTime At, TimeSpan? Offset)>> changes = [];

    public string? Name { get; private set; }

    public List<EventText> Events { get; } = [];

    /// <exception cref="FormatException">The text isn't a whole calendar.</exception>
    public CalendarFile(string text)
    {
        // A long line goes on in the next one, after a space.
        var lines = Continuation().Replace(text.Trim('\uFEFF', ' ', '\r', '\n'), "").Split('\n', StringSplitOptions.TrimEntries);
        if (!Is(lines[0], "BEGIN:VCALENDAR")) throw new FormatException("The link doesn't lead to a calendar.");
        // Half a calendar would look like the other half was deleted.
        if (!Is(lines[^1], "END:VCALENDAR")) throw new FormatException("The calendar arrived incomplete.");

        // Zones first, since they can come after the events.
        List<string>? zone = null;
        foreach (var line in lines)
        {
            if (Is(line, "BEGIN:VTIMEZONE")) zone = [];
            else if (Is(line, "END:VTIMEZONE")) zone = null;
            else if (zone is not null && line.StartsWith("TZID", StringComparison.OrdinalIgnoreCase))
                zones[line[(line.IndexOf(':') + 1)..].Trim('"')] = zone;
            else zone?.Add(line);
        }

        EventText? current = null;
        // Above zero inside a part of an event, such as its alarm.
        var depth = 0;
        foreach (var line in lines)
        {
            if (Is(line, "BEGIN:VEVENT")) current = new EventText();
            else if (Is(line, "END:VEVENT") && current is not null)
            {
                Events.Add(current);
                current = null;
            }
            else if (current is null)
            {
                if (line.StartsWith("X-WR-CALNAME", StringComparison.OrdinalIgnoreCase)) Name = Unescape(line[(line.IndexOf(':') + 1)..]);
            }
            else if (line.StartsWith("BEGIN:", StringComparison.OrdinalIgnoreCase)) depth++;
            else if (line.StartsWith("END:", StringComparison.OrdinalIgnoreCase)) depth--;
            else if (depth == 0 && KeptLines.Contains(line[..Math.Max(line.IndexOfAny([':', ';']), 0)])) Add(line, current);
        }
    }

    /// <summary>What a local time is by the rules the file gives for a zone, or null if it gives none.</summary>
    public DateTimeOffset? ToInstant(DateTime local, string zone)
    {
        if (!zones.ContainsKey(zone)) return null;
        if (!changes.TryGetValue((zone, local.Year), out var known))
            changes[(zone, local.Year)] = known = Changes(zone, new DateTime(local.Year + 1, 1, 1));
        return known.LastOrDefault(change => change.At <= local).Offset is { } offset
            ? new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), offset)
            : null;
    }

    private void Add(string line, EventText current)
    {
        var match = ZoneParameter().Match(line);
        if (match.Success)
        {
            var id = match.Groups["id"].Value;
            // Outlook's own name for UTC.
            if (id.Equals("tzone://Microsoft/Utc", StringComparison.OrdinalIgnoreCase)) id = "UTC";
            // A zone only this file knows. The library then takes the time as it stands.
            var isOwn = !IsKnown(id) && zones.ContainsKey(id);
            if (isOwn && Is(line[..match.Index], "DTSTART")) current.OwnZone = id;
            line = line[..match.Index] + (isOwn ? "" : $";TZID=\"{id}\"") + line[(match.Index + match.Length)..];
        }
        current.Lines.Add(line);
    }

    /// <summary>When a zone's offset changes, up to a time, in order.</summary>
    private List<(DateTime At, TimeSpan? Offset)> Changes(string zone, DateTime until)
    {
        List<(DateTime At, TimeSpan? Offset)> found = [];
        List<string> part = [];
        foreach (var line in zones[zone])
        {
            // Winter and summer time are a part each.
            if (line.StartsWith("BEGIN:", StringComparison.OrdinalIgnoreCase)) part = [];
            else if (line.StartsWith("END:", StringComparison.OrdinalIgnoreCase))
            {
                var offset = OffsetTo().Match(string.Join('\n', part));
                if (!offset.Success) continue;
                var size = new TimeSpan(int.Parse(offset.Groups[2].Value), int.Parse(offset.Groups[3].Value), 0);
                var signed = offset.Groups[1].Value == "-" ? -size : size;
                var dates = new EventText();
                dates.Lines.AddRange(part.Where(kept => kept.StartsWith("DTSTART", StringComparison.OrdinalIgnoreCase)
                    || kept.StartsWith("RRULE", StringComparison.OrdinalIgnoreCase)
                    || kept.StartsWith("RDATE", StringComparison.OrdinalIgnoreCase)));
                found.AddRange(EventText.Load([dates])
                    .GetOccurrences()
                    .Select(occurrence => occurrence.Period.StartTime.Value)
                    .TakeWhile(at => at < until)
                    .Select(at => (at, (TimeSpan?)signed)));
            }
            else part.Add(line);
        }
        return [.. found.OrderBy(change => change.At)];
    }

    private static bool IsKnown(string zone)
    {
        try
        {
            _ = new CalDateTime(new DateTime(2000, 1, 1, 12, 0, 0), zone).AsUtc;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    internal static string Unescape(string text) =>
        text.Replace(@"\n", " ").Replace(@"\,", ",").Replace(@"\;", ";").Replace(@"\\", @"\");

    private static bool Is(string line, string other) => line.Equals(other, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\r?\n[ \t]")]
    private static partial Regex Continuation();

    // Outlook leaves out the quotes that its own zone names need for their colon.
    [GeneratedRegex("""
        ;TZID=("(?<id>[^"]*)"|(?<id>tzone://[^:;]*|[^:;]*))
        """, RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex ZoneParameter();

    [GeneratedRegex(@"^TZOFFSETTO:([+-])(\d\d)(\d\d)", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex OffsetTo();
}
