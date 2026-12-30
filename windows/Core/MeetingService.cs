using System.Text.RegularExpressions;

namespace Jumpscare;

/// <summary>What a meeting link opens. <see cref="Meeting.FindLink"/> only finds these three.</summary>
public enum MeetingService { Meet, Zoom, Teams }

public static partial class MeetingServices
{
    public static MeetingService Of(Uri link) =>
        link.Host.EndsWith("google.com", StringComparison.Ordinal) ? MeetingService.Meet
        : link.Host.EndsWith("zoom.us", StringComparison.Ordinal) ? MeetingService.Zoom
        : MeetingService.Teams;

    /// <summary>
    /// The link that opens a meeting in the Zoom or Teams app, skipping the web page.
    /// Null for the kinds of link those apps don't take, such as Zoom's personal rooms.
    /// </summary>
    public static string? AppLink(Uri link)
    {
        switch (Of(link))
        {
            case MeetingService.Zoom:
                var meeting = ZoomMeeting().Match(link.AbsolutePath);
                if (!meeting.Success) return null;
                var query = link.Query.Length > 1 ? $"&{link.Query[1..]}" : "";
                return $"zoommtg://{link.Host}/join?confno={meeting.Groups[1].Value}{query}";
            case MeetingService.Teams:
                return link.AbsolutePath.StartsWith("/l/meetup-join/", StringComparison.Ordinal)
                    ? $"msteams:{link.PathAndQuery}"
                    : null;
            default:
                return null;
        }
    }

    [GeneratedRegex(@"^/j/(\d+)/?$")]
    private static partial Regex ZoomMeeting();
}
