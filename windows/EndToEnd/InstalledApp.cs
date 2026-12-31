using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Windows.Automation;
using Microsoft.Win32;

namespace Jumpscare.EndToEnd;

/// <summary>Installs the app, and stands in for the websites it talks to.</summary>
public sealed class InstalledApp : IDisposable
{
    public const string Address = "http://127.0.0.1:8123";
    public const string CalendarLink = $"{Address}/calendar/ical/sam%40example.com/private-0123/basic.ics";
    /// <summary>Says it is compressed, in letters nobody knows, and is neither.</summary>
    public const string BrokenPage = "/broken.ics";
    private const string Themes = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static readonly string Roaming =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jumpscare");
    public static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Jumpscare");
    public static readonly string Program = Path.Combine(Folder, "Jumpscare.exe");

    private readonly HttpListener server = new();

    /// <summary>What the stand-in websites answer. Anything else is a 404.</summary>
    public Dictionary<string, byte[]> Pages { get; } = [];

    public InstalledApp()
    {
        server.Prefixes.Add($"{Address}/");
        server.Start();
        _ = Task.Run(Serve);
    }

    public static Process[] Running => Process.GetProcessesByName("Jumpscare");

    /// <summary>One of the files the workflow builds.</summary>
    public static string SetupFile(string name) =>
        Path.GetFullPath(name, Environment.GetEnvironmentVariable("SETUPS") ?? throw new InvalidOperationException("Set SETUPS"));

    public static async Task Install(string setup)
    {
        using var process = Process.Start(setup, "/S");
        await process.WaitForExitAsync();
        Assert.Equal(0, process.ExitCode);
        await Desktop.WaitUntil("running app", () => Running.Length == 1);
    }

    public static async Task Quit()
    {
        foreach (var process in Running) process.Kill();
        await Desktop.WaitUntil("app that quit", () => Running.Length == 0);
    }

    public static async Task StartFresh(bool isDark = false)
    {
        await Quit();
        if (Directory.Exists(Roaming)) Directory.Delete(Roaming, recursive: true);
        using (var run = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true))
            run?.DeleteValue("Jumpscare", throwOnMissingValue: false);
        Registry.SetValue(Themes, "AppsUseLightTheme", isDark ? 0 : 1);
        Registry.SetValue(Themes, "SystemUsesLightTheme", isDark ? 0 : 1);
        Process.Start(Program).Dispose();
    }

    public void SetCalendar(params string[] events) =>
        Pages[new Uri(CalendarLink).AbsolutePath] = Encoding.UTF8.GetBytes(
            $"BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//Test//EN\r\nX-WR-CALNAME:Work\r\n{string.Concat(events)}END:VCALENDAR\r\n");

    public static string Event(string title, DateTime start, string more = "") =>
        $"BEGIN:VEVENT\r\nUID:{title}\r\nDTSTART:{start.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture)}\r\n"
        + $"SUMMARY:{title}\r\n{more}END:VEVENT\r\n";

    /// <summary>Goes through the welcome window like a new user.</summary>
    public static async Task AddCalendar()
    {
        var welcome = await Desktop.WaitFor("welcome window", () => Desktop.Window("Welcome to Jumpscare"));
        await welcome.Type("Link", CalendarLink);
        welcome.Press("AddButton");
        await Desktop.WaitUntil("added calendar", () => welcome.Texts().Contains("Added: Work"));
        welcome.Press("DoneButton");
    }

    public static AutomationElement? SplashWindow => Desktop.Window("Jumpscare splash");

    public void Dispose()
    {
        foreach (var process in Running) process.Kill();
        server.Close();
    }

    private async Task Serve()
    {
        while (server.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await server.GetContextAsync();
            }
            catch (Exception error) when (error is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
            if (context.Request.Url!.AbsolutePath == BrokenPage)
            {
                context.Response.Headers["Content-Encoding"] = "gzip";
                context.Response.ContentType = "text/calendar; charset=nonsense";
                await context.Response.OutputStream.WriteAsync("not gzip"u8.ToArray());
            }
            else if (Pages.TryGetValue(context.Request.Url!.AbsolutePath, out var page)) await context.Response.OutputStream.WriteAsync(page);
            else context.Response.StatusCode = 404;
            context.Response.Close();
        }
    }
}
