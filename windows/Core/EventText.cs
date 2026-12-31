using System.Globalization;
using System.Text.RegularExpressions;
using Calendar = Ical.Net.Calendar;

namespace Jumpscare;

/// <summary>One event of a <see cref="CalendarFile"/>, not read yet.</summary>
internal sealed partial class EventText
{
    public List<string> Lines { get; } = [];

    /// <summary>The zone it starts in, or null if it doesn't name one.</summary>
    public string? Zone => Lines.Find(line => line.StartsWith("DTSTART", StringComparison.OrdinalIgnoreCase)) is { } start
        ? CalendarFile.ZoneOf(start) ?? (start.EndsWith('Z') ? "UTC" : null)
        : null;

    public bool Repeats => Value("RRULE") is not null || Value("RDATE") is not null;

    public string? Uid => Value("UID");

    public string Title => Value("SUMMARY") is { Length: > 0 } title ? CalendarFile.Unescape(title) : "Untitled";

    /// <summary>
    /// Whether it could be a meeting in a period, judged without reading it. In doubt, yes.
    /// </summary>
    public bool MayFallBetween(DateTimeOffset from, DateTimeOffset to)
    {
        // Without a time it lasts all day, and those don't count.
        if (Value("DTSTART") is { } day && !day.Contains('T')) return false;
        // A day extra on both sides, because its zone may be what can't be read.
        var first = from.UtcDateTime.Date.AddDays(-1);
        var last = to.UtcDateTime.Date.AddDays(1);
        if (Value("RRULE") is { } rule)
            return Date(Until().Match(rule).Value) is not { } until || until >= first;
        return Value("RDATE") is not null || Date(Value("DTSTART")) is not { } start || (start >= first && start <= last);
    }

    /// <summary>Reads events that belong together, such as a series and its moved occurrences.</summary>
    public static Calendar Load(IEnumerable<EventText> events)
    {
        var text = string.Concat(events.Select(calendarEvent => $"BEGIN:VEVENT\r\n{string.Join("\r\n", calendarEvent.Lines)}\r\nEND:VEVENT\r\n"));
        return Calendar.Load($"BEGIN:VCALENDAR\r\nVERSION:2.0\r\n{text}END:VCALENDAR\r\n")
            ?? throw new FormatException("The event is empty.");
    }

    private string? Value(string name)
    {
        var line = Lines.Find(line => line.StartsWith(name, StringComparison.OrdinalIgnoreCase)
            && line.Length > name.Length && line[name.Length] is ':' or ';');
        return line is null ? null : line[name.Length] == ':' ? line[(name.Length + 1)..] : line[(line.LastIndexOf(':') + 1)..];
    }

    private static DateTime? Date(string? text) =>
        text is not null && EightDigits().Match(text) is { Success: true } digits
        && DateTime.TryParseExact(digits.Value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    [GeneratedRegex(@"\d{8}")]
    private static partial Regex EightDigits();

    [GeneratedRegex(@"(?<=UNTIL=)\d{8}", RegexOptions.IgnoreCase)]
    private static partial Regex Until();
}
