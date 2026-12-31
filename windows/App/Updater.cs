using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Threading;

namespace Jumpscare;

/// <summary>
/// Keeps the app up to date. Downloads a new version, checks it was signed with our key,
/// and swaps it in at a quiet moment, since the app is hardly ever quit.
/// </summary>
public sealed class Updater
{
    private static readonly TimeSpan CheckEvery = TimeSpan.FromDays(1);
    private static readonly TimeSpan RetryAfter = TimeSpan.FromHours(1);
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Jumpscare", "Update");

    private readonly HttpClient client = new() { Timeout = TimeSpan.FromMinutes(10) };
    private readonly Preferences preferences;
    private readonly Func<bool> isQuiet;
    private readonly Action quit;
    private DateTimeOffset nextCheck = DateTimeOffset.Now.AddSeconds(10);
    private string? installer;
    private bool isBusy;

    public static Version Current { get; } = Assembly.GetExecutingAssembly().GetName().Version!;

    /// <summary>As released, such as 1.4 and not 1.4.0.0.</summary>
    public static string CurrentName => Current.Build > 0 ? Current.ToString(3) : Current.ToString(2);

    public Updater(Preferences preferences, Func<bool> isQuiet, Action quit)
    {
        this.preferences = preferences;
        this.isQuiet = isQuiet;
        this.quit = quit;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        timer.Tick += async (_, _) => await Tick();
        timer.Start();
    }

    /// <summary>Someone asked, so this always answers.</summary>
    public async Task CheckNow()
    {
        if (isBusy)
        {
            Say("Jumpscare is already looking for an update. Try again in a minute.", MessageBoxButton.OK);
            return;
        }
        isBusy = true;
        try
        {
            if (await Find() is not { } update)
            {
                Say($"You have the newest version, {CurrentName}.", MessageBoxButton.OK);
            }
            else if (Say($"Version {update.Version} is available. You have {CurrentName}. Install it now?", MessageBoxButton.YesNo)
                == MessageBoxResult.Yes)
            {
                Install(await Download(update));
            }
        }
        catch (Exception error) when (IsExpected(error))
        {
            Say("Couldn't get the update. Check your internet connection and try again.", MessageBoxButton.OK);
        }
        finally
        {
            isBusy = false;
        }
    }

    private async Task Tick()
    {
        if (isBusy || !preferences.UpdatesAutomatically) return;
        isBusy = true;
        try
        {
            if (installer is null && DateTimeOffset.Now >= nextCheck)
            {
                nextCheck = DateTimeOffset.Now + RetryAfter;
                if (await Find() is { } update) installer = await Download(update);
                nextCheck = DateTimeOffset.Now + CheckEvery;
            }
            if (installer is { } ready && preferences.UpdatesAutomatically && isQuiet())
            {
                // Not again if it fails, but at the next check.
                installer = null;
                Install(ready);
            }
        }
        catch (Exception error) when (IsExpected(error))
        {
            // Tries again after RetryAfter.
            Debug.WriteLine(error);
        }
        finally
        {
            isBusy = false;
        }
    }

    /// <summary>The newer version on GitHub, or null.</summary>
    private async Task<Update?> Find()
    {
        var update = Update.Parse(await client.GetStringAsync(Setting("UpdateFeed")), Setting("UpdateKey"))
            ?? throw new InvalidDataException("The update feed isn't signed with our key.");
        // An older one could be a real but outdated feed that someone sends again.
        return Comparable(update.Version) > Comparable(Current) ? update : null;
    }

    private async Task<string> Download(Update update)
    {
        var bytes = await client.GetByteArrayAsync(update.Url);
        if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(update.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The download isn't the one that was signed.");
        Directory.CreateDirectory(Folder);
        var path = Path.Combine(Folder, "Jumpscare-Setup.exe");
        await File.WriteAllBytesAsync(path, bytes);
        return path;
    }

    /// <summary>The installer waits for this copy to quit, replaces it and opens the new one.</summary>
    private void Install(string path)
    {
        Process.Start(path, "/S").Dispose();
        quit();
    }

    /// <summary>1.4 and 1.4.0.0 are the same version, but not to .NET.</summary>
    private static Version Comparable(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0));

    private static bool IsExpected(Exception error) =>
        error is HttpRequestException or OperationCanceledException or IOException
            or InvalidDataException or UnauthorizedAccessException or Win32Exception;

    private static string Setting(string name) =>
        Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(setting => setting.Key == name).Value!;

    private static MessageBoxResult Say(string text, MessageBoxButton buttons) =>
        MessageBox.Show(text, "Jumpscare", buttons);
}
