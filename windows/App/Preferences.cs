using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace Jumpscare;

/// <summary>A calendar someone added by its private link.</summary>
public sealed record CalendarSource(Uri Link, string Name, bool IsIncluded = true);

public sealed class Preferences
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string AppName = "Jumpscare";
    private static readonly string File = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName, "settings.json");

    private Saved saved = Load();

    public event Action? Changed;

    public int LeadMinutes
    {
        get => saved.LeadMinutes;
        set => Save(saved with { LeadMinutes = Math.Clamp(value, 1, 60) });
    }

    public bool UpdatesAutomatically
    {
        get => saved.UpdatesAutomatically;
        set => Save(saved with { UpdatesAutomatically = value });
    }

    public IReadOnlyList<CalendarSource> Calendars { get; private set; }

    public Preferences() => Calendars = [.. saved.Calendars.Select(Unprotect).OfType<CalendarSource>()];

    public void SetCalendars(IEnumerable<CalendarSource> calendars)
    {
        Calendars = [.. calendars];
        Save(saved with { Calendars = [.. Calendars.Select(Protect)] });
    }

    /// <summary>Read from Windows each time, since it can also change in Task Manager and Settings.</summary>
    public bool OpensAtLogin
    {
        get
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey);
            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey);
            // Windows marks an app that was turned off with an odd first byte.
            var isTurnedOff = approved?.GetValue(AppName) is byte[] { Length: > 0 } state && state[0] % 2 == 1;
            return run?.GetValue(AppName) is string && !isTurnedOff;
        }
        set
        {
            using var run = Registry.CurrentUser.CreateSubKey(RunKey);
            using var approved = Registry.CurrentUser.CreateSubKey(ApprovedKey);
            approved.DeleteValue(AppName, throwOnMissingValue: false);
            if (value) run.SetValue(AppName, $"\"{Environment.ProcessPath}\"");
            else run.DeleteValue(AppName, throwOnMissingValue: false);
            Changed?.Invoke();
        }
    }

    private void Save(Saved changed)
    {
        saved = changed;
        Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        // Written beside it first, so a crash halfway can't lose the settings.
        var temporary = File + ".new";
        System.IO.File.WriteAllText(temporary, JsonSerializer.Serialize(saved));
        System.IO.File.Move(temporary, File, overwrite: true);
        Changed?.Invoke();
    }

    private static Saved Load()
    {
        try
        {
            return JsonSerializer.Deserialize<Saved>(System.IO.File.ReadAllText(File)) ?? new Saved();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Saved();
        }
    }

    /// <summary>The link is as good as a password, so only this Windows user can read it back.</summary>
    private static SavedCalendar Protect(CalendarSource calendar) => new(
        Convert.ToBase64String(ProtectedData.Protect(
            Encoding.UTF8.GetBytes(calendar.Link.AbsoluteUri), null, DataProtectionScope.CurrentUser)),
        calendar.Name, calendar.IsIncluded);

    /// <summary>Null if the settings were copied from another PC or user, whose key Windows doesn't have here.</summary>
    private static CalendarSource? Unprotect(SavedCalendar calendar)
    {
        try
        {
            var link = ProtectedData.Unprotect(Convert.FromBase64String(calendar.Link), null, DataProtectionScope.CurrentUser);
            return new CalendarSource(new Uri(Encoding.UTF8.GetString(link)), calendar.Name, calendar.IsIncluded);
        }
        catch (Exception error) when (error is CryptographicException or FormatException)
        {
            return null;
        }
    }

    private sealed record Saved
    {
        public int LeadMinutes { get; init; } = 1;
        public bool UpdatesAutomatically { get; init; } = true;
        public SavedCalendar[] Calendars { get; init; } = [];
    }

    private sealed record SavedCalendar(string Link, string Name, bool IsIncluded);
}
