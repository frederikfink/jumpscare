using System.Text.RegularExpressions;

namespace Jumpscare;

/// <summary>Moving an event changes its start, so the moved event counts as a new meeting.</summary>
public readonly record struct MeetingId(string Event, DateTimeOffset Start);

public sealed partial record Meeting(MeetingId Id, string Title, Uri? Link)
{
    /// <summary>The first Meet, Zoom or Teams link in an event's url, location and notes.</summary>
    public static Uri? FindLink(string text)
    {
        var match = LinkPattern().Match(text);
        if (!match.Success) return null;
        var link = match.Value.Replace("&amp;", "&").TrimEnd('.', ',', ';', ':', '!', '?', ')', ']');
        return Uri.TryCreate(link, UriKind.Absolute, out var uri) ? uri : null;
    }

    [GeneratedRegex(
        """
        https://(meet\.google\.com/([a-z]{3}-[a-z]{4}-[a-z]{3}|lookup/)|([a-z0-9-]+\.)*zoom\.us/(j|my|w|s)/|teams\.microsoft\.com/(l/meetup-join|meet)/|teams\.live\.com/meet/)[^\s"'<>]*
        """,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LinkPattern();
}
