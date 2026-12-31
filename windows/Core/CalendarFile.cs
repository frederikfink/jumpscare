using System.Globalization;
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
    private readonly Dictionary<(string Zone, int Year), List<Change>> changes = [];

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
            else zone?.Add(FarEnd().Replace(line, "2200"));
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

    /// <summary>
    /// Whether to go by the file's own rules for a zone. They come first, since countries
    /// change theirs and the library then has old ones. But some files list the changes one
    /// by one and stop years ago, and then the library knows better.
    /// </summary>
    private bool HasRules(string zone, int year)
    {
        if (!zones.ContainsKey(zone)) return false;
        var known = Changes(zone, year);
        return known.Count > 0 && (known.Count == 1 || known[^1].Local.Year >= year || !IsKnown(zone));
    }

    /// <summary>The moment of a local time.</summary>
    /// <exception cref="FormatException">Neither knows the zone.</exception>
    public DateTimeOffset ToInstant(DateTime local, string zone)
    {
        if (HasRules(zone, local.Year) && Changes(zone, local.Year).LastOrDefault(change => change.Local <= local) is { } change)
            return new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), change.Offset);
        return IsKnown(zone)
            ? new DateTimeOffset(new CalDateTime(local, zone).AsUtc)
            : throw new FormatException($"Nobody knows the zone {zone}.");
    }

    /// <summary>Whether the library has rules for a zone. It only says so by failing.</summary>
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

    /// <summary>
    /// The same event with every time on the clock of one zone, and without naming it. The
    /// library then compares them as they stand, instead of by rules it may not know.
    /// </summary>
    public EventText OnClockOf(string zone, EventText original)
    {
        var converted = new EventText();
        foreach (var line in original.Lines)
        {
            var colon = line.IndexOf(':', ZoneParameter().Match(line) is { Success: true } match ? match.Index + match.Length : 0);
            var (name, value) = (line[..colon], line[colon..]);
            if (name.Equals("RRULE", StringComparison.OrdinalIgnoreCase) || HasTimes().IsMatch(name))
            {
                var ownZone = ZoneOf(line);
                name = ZoneParameter().Replace(name, "");
                value = Time().Replace(value, time => OnClockOf(zone, time.Value, ownZone));
            }
            converted.Lines.Add(name + value);
        }
        return converted;
    }

    private string OnClockOf(string zone, string text, string? ownZone)
    {
        var isUtc = text.EndsWith('Z');
        text = text.TrimEnd('Z');
        if ((!isUtc && (ownZone is null || ownZone == zone))
            || !DateTime.TryParseExact(text, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)) return text;
        var utc = isUtc ? time : ToInstant(time, ownZone!).UtcDateTime;
        return ToLocal(utc, zone).ToString(TimeFormat, CultureInfo.InvariantCulture);
    }

    private DateTime ToLocal(DateTime utc, string zone) =>
        HasRules(zone, utc.Year) && Changes(zone, utc.Year).LastOrDefault(change => change.Utc <= utc) is { } change ? utc + change.Offset
        : IsKnown(zone) ? new CalDateTime(utc, "UTC").ToTimeZone(zone).Value
        : throw new FormatException($"Nobody knows the zone {zone}.");

    /// <summary>The zone a line names, or null.</summary>
    public static string? ZoneOf(string line)
    {
        var match = ZoneParameter().Match(line);
        if (!match.Success) return null;
        var id = match.Groups["id"].Value;
        // Outlook's own name for UTC.
        return id.Equals("tzone://Microsoft/Utc", StringComparison.OrdinalIgnoreCase) ? "UTC" : id;
    }

    /// <summary>
    /// With an end the library can count to, since "never" is sometimes the year 9999. And
    /// with the quotes a zone's name needs when it has a colon, which Outlook leaves out.
    /// </summary>
    private static void Add(string line, EventText current)
    {
        if (line.StartsWith("RRULE", StringComparison.OrdinalIgnoreCase)) line = FarEnd().Replace(line, "2200");
        var match = ZoneParameter().Match(line);
        current.Lines.Add(match.Success
            ? $"{line[..match.Index]};TZID=\"{ZoneOf(line)}\"{line[(match.Index + match.Length)..]}"
            : line);
    }

    /// <summary>When a zone's offset changes, up to and including a year, in order.</summary>
    private List<Change> Changes(string zone, int year)
    {
        if (changes.TryGetValue((zone, year), out var known)) return known;
        List<Change> found = [];
        List<string> part = [];
        foreach (var line in zones[zone])
        {
            // Winter and summer time are a part each.
            if (line.StartsWith("BEGIN:", StringComparison.OrdinalIgnoreCase)) part = [];
            else if (!line.StartsWith("END:", StringComparison.OrdinalIgnoreCase)) part.Add(line);
            else if (Offset("TZOFFSETTO", part) is { } offset)
            {
                var before = Offset("TZOFFSETFROM", part) ?? offset;
                var dates = new EventText();
                dates.Lines.AddRange(part.Where(kept => kept.StartsWith("DTSTART", StringComparison.OrdinalIgnoreCase)
                    || kept.StartsWith("RRULE", StringComparison.OrdinalIgnoreCase)
                    || kept.StartsWith("RDATE", StringComparison.OrdinalIgnoreCase)));
                found.AddRange(EventText.Load([dates])
                    .GetOccurrences()
                    .Select(occurrence => occurrence.Period.StartTime.Value)
                    .TakeWhile(local => local.Year <= year)
                    // The clock shows the old time at the moment it changes.
                    .Select(local => new Change(local, local.Year > 1 ? local - before : local, offset)));
            }
        }
        return changes[(zone, year)] = [.. found.OrderBy(change => change.Local)];
    }

    private static TimeSpan? Offset(string name, List<string> part)
    {
        var line = part.Find(line => line.StartsWith($"{name}:", StringComparison.OrdinalIgnoreCase));
        if (line is null || OffsetValue().Match(line) is not { Success: true } match) return null;
        var size = new TimeSpan(int.Parse(match.Groups[2].Value), int.Parse(match.Groups[3].Value), 0);
        return match.Groups[1].Value == "-" ? -size : size;
    }

    internal static string Unescape(string text) =>
        text.Replace(@"\n", " ").Replace(@"\,", ",").Replace(@"\;", ";").Replace(@"\\", @"\");

    private static bool Is(string line, string other) => line.Equals(other, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\r?\n[ \t]")]
    private static partial Regex Continuation();

    /// <summary>A time zone's new offset, and when it starts.</summary>
    private sealed record Change(DateTime Local, DateTime Utc, TimeSpan Offset);

    private const string TimeFormat = "yyyyMMdd'T'HHmmss";

    // Among a line's own parameters, so before its first colon. Outlook leaves out the quotes
    // that its own zone names need for theirs.
    [GeneratedRegex("""
        (?<=^[^:]*);TZID=("(?<id>[^"]*)"|(?<id>tzone://[^:;]*|[^:;]*))
        """, RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex ZoneParameter();

    [GeneratedRegex("^(DTSTART|DTEND|RDATE|EXDATE|RECURRENCE-ID)(;|$)", RegexOptions.IgnoreCase)]
    private static partial Regex HasTimes();

    [GeneratedRegex(@"(?<=UNTIL=)[3-9]\d{3}", RegexOptions.IgnoreCase)]
    private static partial Regex FarEnd();

    [GeneratedRegex(@"\d{8}T\d{6}Z?")]
    private static partial Regex Time();

    [GeneratedRegex(@":([+-])(\d\d)(\d\d)")]
    private static partial Regex OffsetValue();
}
