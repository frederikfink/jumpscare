using System.Diagnostics;

namespace Jumpscare.EndToEnd;

/// <summary>
/// Uses two versions built with a throwaway key and a feed on this PC. Otherwise they're the
/// same as the download.
/// </summary>
[Collection("one desktop")]
public sealed class UpdateTests
{
    private static string? InstalledVersion => FileVersionInfo.GetVersionInfo(InstalledApp.Program).ProductVersion;

    [Fact(Timeout = 300_000)]
    public async Task UpdatesItselfButOnlyToWhatWeSigned()
    {
        using var app = new InstalledApp();
        var feed = await File.ReadAllTextAsync(InstalledApp.SetupFile("1.1.txt"));
        var setup = await File.ReadAllBytesAsync(InstalledApp.SetupFile("1.1.exe"));
        app.SetCalendar();
        app.Pages["/Jumpscare-Setup.exe"] = setup;

        // An edited feed.
        app.Pages["/windows-update.txt"] = System.Text.Encoding.UTF8.GetBytes(feed.Replace("1.1", "9.9"));
        await InstalledApp.Install(InstalledApp.SetupFile("1.0.exe"));
        await InstalledApp.StartFresh();
        await InstalledApp.AddCalendar();
        await Task.Delay(35_000);
        Assert.Equal("1.0", InstalledVersion);

        // A changed download.
        app.Pages["/windows-update.txt"] = System.Text.Encoding.UTF8.GetBytes(feed);
        app.Pages["/Jumpscare-Setup.exe"] = [.. setup[..^1], (byte)(setup[^1] ^ 1)];
        await Restart();
        await Task.Delay(35_000);
        Assert.Equal("1.0", InstalledVersion);
        Assert.Single(InstalledApp.Running);

        // The real one, though not while a meeting is near.
        app.Pages["/Jumpscare-Setup.exe"] = setup;
        app.SetCalendar(InstalledApp.Event("Planning", DateTime.Now.AddMinutes(1.5)));
        await Restart();
        await Task.Delay(40_000);
        Assert.Equal("1.0", InstalledVersion);

        app.SetCalendar();
        await Restart();
        await Desktop.WaitUntil("update", () => File.Exists(InstalledApp.Program) && InstalledVersion == "1.1", 60);
        await Desktop.WaitUntil("reopened app", () => InstalledApp.Running.Length == 1, 20);
        // It kept the calendar, or it would show the welcome window.
        await Task.Delay(5000);
        Assert.Null(Desktop.Window("Welcome to Jumpscare"));
    }

    private static async Task Restart()
    {
        await InstalledApp.Quit();
        Process.Start(InstalledApp.Program).Dispose();
    }
}
