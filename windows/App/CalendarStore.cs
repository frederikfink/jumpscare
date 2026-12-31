using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows.Threading;

namespace Jumpscare;

/// <summary>Keeps the meetings of every added calendar up to date.</summary>
public sealed class CalendarStore
{
    private const int LargestCalendar = 64 * 1024 * 1024;
    private static readonly TimeSpan RefreshEvery = TimeSpan.FromMinutes(5);
    /// <summary>Right after login or sleep, the network often isn't there yet.</summary>
    private static readonly TimeSpan RetryEvery = TimeSpan.FromSeconds(30);

    private readonly HttpClient client = new(new SocketsHttpHandler
    {
        AutomaticDecompression = System.Net.DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    })
    {
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = LargestCalendar,
        DefaultRequestHeaders = { CacheControl = new CacheControlHeaderValue { NoCache = true } },
    };
    private readonly Preferences preferences;
    private readonly Dictionary<Uri, CalendarFeed> feeds = [];
    private readonly Dictionary<Uri, string> problems = [];
    private readonly DispatcherTimer timer = new() { Interval = RefreshEvery };
    private bool isRefreshing;
    private bool isOffline;

    public event Action? Changed;

    public CalendarStore(Preferences preferences)
    {
        this.preferences = preferences;
        timer.Tick += async (_, _) => await Refresh();
        timer.Start();
        _ = Refresh();
    }

    /// <summary>The meetings of the calendars that are turned on.</summary>
    public IReadOnlyList<Meeting> Meetings =>
        // The same invitation can sit in two calendars.
        [.. preferences.Calendars
            .Where(calendar => calendar.IsIncluded)
            .SelectMany(calendar => feeds.GetValueOrDefault(calendar.Link)?.Meetings ?? [])
            .DistinctBy(meeting => meeting.Id)
            .OrderBy(meeting => meeting.Id.Start)];

    /// <summary>What's wrong with a calendar, or null.</summary>
    public string? Problem(Uri link) =>
        problems.GetValueOrDefault(link)
        ?? (feeds.GetValueOrDefault(link)?.Unreadable is { Count: > 0 } unreadable
            ? $"Can't read {string.Join(", ", unreadable.Distinct().Take(3))}, so it won't appear."
            : null);

    /// <summary>Adds the calendar behind a link. Returns what went wrong, or null.</summary>
    public async Task<string?> Add(string text)
    {
        if (CalendarFeed.ParseLink(text) is not { } link) return "That isn't a calendar link. It starts with https://.";
        if (preferences.Calendars.Any(calendar => calendar.Link == link)) return "You already added this calendar.";
        await Refresh(link);
        if (problems.GetValueOrDefault(link) is { } problem) return problem;
        // Someone can press the button twice while it loads.
        if (preferences.Calendars.All(calendar => calendar.Link != link))
            preferences.SetCalendars([.. preferences.Calendars, new CalendarSource(link, feeds[link].Name ?? link.Host)]);
        Changed?.Invoke();
        return null;
    }

    private async Task Refresh()
    {
        if (isRefreshing) return;
        isRefreshing = true;
        isOffline = false;
        try
        {
            await Task.WhenAll(preferences.Calendars.Select(calendar => Refresh(calendar.Link)));
        }
        finally
        {
            isRefreshing = false;
            timer.Interval = isOffline ? RetryEvery : RefreshEvery;
        }
        Changed?.Invoke();
    }

    /// <summary>Keeps the last meetings when it fails, so losing the network doesn't lose them.</summary>
    private async Task Refresh(Uri link)
    {
        try
        {
            // Calendars are UTF-8, whatever the website says.
            var text = Encoding.UTF8.GetString(await client.GetByteArrayAsync(link));
            feeds[link] = await Task.Run(() => CalendarFeed.Parse(text, link, DateTimeOffset.Now));
            problems.Remove(link);
        }
        catch (FormatException error)
        {
            problems[link] = error.Message;
        }
        catch (HttpRequestException error) when (error.StatusCode is { } status)
        {
            problems[link] = (int)status is 401 or 403 or 404
                ? "The link no longer works. Copy a new one from your calendar."
                : $"The calendar's website has a problem ({(int)status}).";
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException)
        {
            isOffline = true;
            problems[link] = "Can't reach the calendar. Check your internet connection.";
        }
        catch (Exception)
        {
            // Whatever a website sends, it must not close the app before the next meeting.
            problems[link] = "The calendar can't be read.";
        }
    }
}
