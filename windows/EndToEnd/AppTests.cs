using System.Diagnostics;
using System.Windows.Automation;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Jumpscare.EndToEnd;

/// <summary>Installs the real download once, then uses it like a person would.</summary>
public sealed class ReleaseInstall : IAsyncLifetime
{
    public InstalledApp App { get; } = new();

    public async ValueTask InitializeAsync() => await InstalledApp.Install(InstalledApp.SetupFile("release.exe"));

    public ValueTask DisposeAsync()
    {
        App.Dispose();
        return ValueTask.CompletedTask;
    }
}

[Collection("one desktop")]
public sealed class AppTests(ReleaseInstall install) : IClassFixture<ReleaseInstall>
{
    private const byte Enter = 0x0D, Escape = 0x1B, KeyA = 0x41, Alt = 0x12, F4 = 0x73;
    private const string RunKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run";

    private readonly InstalledApp app = install.App;

    /// <summary>On a whole second, since calendars don't store more.</summary>
    private static DateTime In(double seconds)
    {
        var time = DateTime.Now.AddSeconds(seconds);
        return new DateTime(time.Year, time.Month, time.Day, time.Hour, time.Minute, time.Second, DateTimeKind.Local);
    }

    private static Task<AutomationElement> Splash(double seconds = 20) =>
        Desktop.WaitFor("splash", () => InstalledApp.SplashWindow, seconds);

    private static Task SplashGone() => Desktop.WaitUntil("closed splash", () => InstalledApp.SplashWindow is null, 5);

    [Theory(Timeout = 120_000)]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WelcomesANewUser(bool isDark)
    {
        app.SetCalendar(InstalledApp.Event("Planning", In(3600)));
        await InstalledApp.StartFresh(isDark);
        var mode = isDark ? "dark" : "light";
        var welcome = await Desktop.WaitFor("welcome window", () => Desktop.Window("Welcome to Jumpscare"));
        await Task.Delay(500);
        Desktop.Screenshot($"welcome-{mode}");

        await welcome.Type("Link", "sam@example.com");
        welcome.Press("AddButton");
        await Desktop.WaitUntil("complaint", () => welcome.Texts().Contains("isn't a calendar link"));
        await welcome.Type("Link", $"{InstalledApp.Address}/nothing.ics");
        welcome.Press("AddButton");
        await Desktop.WaitUntil("complaint", () => welcome.Texts().Contains("no longer works"));
        await welcome.Type("Link", InstalledApp.CalendarLink);
        welcome.Press("AddButton");
        await Desktop.WaitUntil("added calendar", () => welcome.Texts().Contains("Added: Work"));

        // A website that breaks its promises.
        await welcome.Type("Link", $"{InstalledApp.Address}{InstalledApp.BrokenPage}");
        welcome.Press("AddButton");
        await Desktop.WaitUntil("complaint", () => welcome.Texts().Contains("can't be read"));

        welcome.Press("LoginButton");
        await Desktop.WaitUntil("open at login", () =>
            Registry.GetValue(RunKey, "Jumpscare", null) as string == $"\"{InstalledApp.Program}\"", 5);
        Desktop.Screenshot($"welcome-done-{mode}");

        welcome.Press("TestButton");
        var splash = await Splash();
        Assert.Contains("Test meeting", splash.Texts());
        await Task.Delay(600);
        Desktop.Screenshot($"splash-test-{mode}");
        splash.Press("Dismiss");
        await SplashGone();
        welcome.Press("DoneButton");

        // Opening it again shows the settings of the copy that runs.
        using (var second = Process.Start(InstalledApp.Program)) await second.WaitForExitAsync();
        var settings = await Desktop.WaitFor("settings", () => Desktop.Window("Jumpscare settings"));
        Assert.Single(InstalledApp.Running);
        await Task.Delay(500);
        Desktop.Screenshot($"settings-{mode}");

        var saved = await File.ReadAllTextAsync(Path.Combine(InstalledApp.Roaming, "settings.json"));
        Assert.DoesNotContain("private-0123", saved);

        settings.Press("Custom");
        await settings.Type("Minutes", "7");
        await Desktop.WaitUntil("saved minutes", () =>
            File.ReadAllText(Path.Combine(InstalledApp.Roaming, "settings.json")).Contains("\"LeadMinutes\":7"));
        settings.Press("Remove Work");
        await Desktop.WaitUntil("removed calendar", () => settings.Find("Remove Work") is null);
        settings.Press("OpensAtLogin");
        await Desktop.WaitUntil("cleared open at login", () => Registry.GetValue(RunKey, "Jumpscare", null) is null, 5);
    }

    [Fact(Timeout = 240_000)]
    public async Task InterruptsAndGivesTheKeyboardBack()
    {
        var start = In(80);
        app.SetCalendar(
            InstalledApp.Event("Planning", start, "X-GOOGLE-CONFERENCE:https://meet.google.com/abc-defg-hij\r\n"),
            InstalledApp.Event("Declined", start, "ATTENDEE;PARTSTAT=DECLINED:mailto:sam@example.com\r\n"),
            InstalledApp.Event("Cancelled", start, "STATUS:CANCELLED\r\n"));
        await InstalledApp.StartFresh();
        await InstalledApp.AddCalendar();

        // Someone typing in a full-screen app that also wants to stay on top.
        using var other = new FullScreenApp();
        other.TakeKeyboard();
        await Desktop.WaitUntil("full-screen app in front", () => Desktop.Front == other.Handle);

        var splash = await Splash(40);
        var late = (DateTime.Now - start.AddMinutes(-1)).TotalSeconds;
        Assert.InRange(late, -0.1, 3);
        await Desktop.WaitUntil("splash with the keyboard", () => Desktop.Front == splash.Current.NativeWindowHandle, 2);

        // Neither joins nor dismisses in the first second, nor reaches the app behind.
        Desktop.PressKeys(KeyA, Enter, Escape);
        await Task.Delay(300);
        Assert.NotNull(InstalledApp.SplashWindow);

        var bounds = splash.Current.BoundingRectangle;
        Assert.Equal(
            (Desktop.Screen.X, Desktop.Screen.Y, Desktop.Screen.Width, Desktop.Screen.Height),
            ((int)bounds.X, (int)bounds.Y, (int)bounds.Width, (int)bounds.Height));
        foreach (var (x, y) in new[] { (5, 5), (Desktop.Screen.Width / 2, Desktop.Screen.Height / 2), (Desktop.Screen.Width - 5, Desktop.Screen.Height - 5) })
            Assert.Equal(splash.Current.NativeWindowHandle, (int)Desktop.TopWindowAt(x, y));

        var texts = splash.Texts();
        Assert.Contains("Planning", texts);
        Assert.Matches(@"in (1:00|0:5\d)", texts);
        Assert.DoesNotContain("Declined", texts);
        Assert.DoesNotContain("Cancelled", texts);
        Assert.NotNull(splash.Find("Join Meet"));
        await Task.Delay(1000);
        Desktop.Screenshot("splash-meet");

        if (Desktop.Screen is { Width: var width, Height: var height } && Desktop.Resize(1280, 720))
        {
            await Desktop.WaitUntil("splash that fits the new size", () =>
                InstalledApp.SplashWindow?.Current.BoundingRectangle is { Width: 1280, Height: 720 });
            Desktop.Resize(width, height);
            await Desktop.WaitUntil("splash that fits the old size", () =>
                InstalledApp.SplashWindow?.Current.BoundingRectangle.Width == width);
            await Desktop.WaitUntil("splash with the keyboard", () =>
                Desktop.Front == InstalledApp.SplashWindow?.Current.NativeWindowHandle, 3);
        }
        else
        {
            TestContext.Current.AddWarning("This display can't change size, so that isn't tested.");
        }

        Desktop.PressKeys(Escape);
        await SplashGone();
        await Desktop.WaitUntil("full-screen app in front", () => Desktop.Front == other.Handle, 2);
        Desktop.PressKeys(KeyA);
        await Desktop.WaitUntil("typed letter", () => other.Text.Length > 0, 2);
        Assert.Equal("a", other.Text);
        await Task.Delay(3000);
        Assert.Null(InstalledApp.SplashWindow);
    }

    [Fact(Timeout = 240_000)]
    public async Task SnoozesThenJoinsInZoom()
    {
        // Stands in for Zoom, and writes down the link it gets.
        var received = Path.Combine(Path.GetTempPath(), $"zoom-{Guid.NewGuid():N}.txt");
        const string scheme = @"HKEY_CURRENT_USER\Software\Classes\zoommtg";
        Registry.SetValue(scheme, "URL Protocol", "");
        Registry.SetValue(
            $@"{scheme}\shell\open\command", "",
            $"powershell.exe -NoProfile -WindowStyle Hidden -Command \"Set-Content -LiteralPath '{received}' -Value '%1'\"");
        try
        {
            var start = In(65);
            const string link = "LOCATION:https://acme.zoom.us/j/123456789?pwd=a1B2.1\r\n";
            app.SetCalendar(InstalledApp.Event("Review", start, link), InstalledApp.Event("Budget & goals for next year", start));
            await InstalledApp.StartFresh(isDark: true);
            await InstalledApp.AddCalendar();

            var splash = await Splash(30);
            await Task.Delay(700);
            Desktop.Screenshot("splash-two-meetings");
            Assert.Contains("Review", splash.Texts());
            Assert.Contains("Budget & goals for next year", splash.Texts());
            splash.Find("Snooze")!.Click();
            var snoozed = DateTime.Now;
            await SplashGone();

            await Splash(70);
            Assert.InRange((DateTime.Now - snoozed).TotalSeconds, 58, 64);
            Desktop.PressKeys(Alt, F4);
            await Task.Delay(1300);
            Assert.NotNull(InstalledApp.SplashWindow);
            Desktop.PressKeys(Enter);
            await SplashGone();
            await Desktop.WaitUntil("link in Zoom", () => File.Exists(received), 30);
            await Task.Delay(500);
            Assert.Equal("zoommtg://acme.zoom.us/join?confno=123456789&pwd=a1B2.1", (await File.ReadAllTextAsync(received)).Trim());
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\zoommtg");
        }
    }

    [Fact(Timeout = 240_000)]
    public async Task StaysAwayFromACalendarThatIsOff()
    {
        app.SetCalendar(InstalledApp.Event("Planning", In(75)));
        await InstalledApp.StartFresh();
        await InstalledApp.AddCalendar();
        using (var second = Process.Start(InstalledApp.Program)) await second.WaitForExitAsync();
        var settings = await Desktop.WaitFor("settings", () => Desktop.Window("Jumpscare settings"));
        settings.Press("Work");
        await Task.Delay(25_000);
        Assert.Null(InstalledApp.SplashWindow);
        settings.Press("Work");
        await Splash(3);
    }

    /// <summary>Like most laptops, where Windows makes everything 125% or 150% as large.</summary>
    [Fact(Timeout = 240_000)]
    public async Task CoversAScaledDisplay()
    {
        var size = Desktop.Screen.Size;
        app.SetCalendar(InstalledApp.Event("Planning", In(3600)));
        await InstalledApp.StartFresh();
        var welcome = await Desktop.WaitFor("welcome window", () => Desktop.Window("Welcome to Jumpscare"));
        try
        {
            Assert.True(Desktop.Resize(1920, 1080), "Can't resize the display");
            welcome.Press("TestButton");
            await Splash();
            await CoversTheScreen(1920, 1080);

            // While it shows.
            Assert.True(Desktop.Scale(2), "Can't scale the display");
            await Desktop.WaitUntil("scaled display", () => Desktop.Dpi > 96, 5);
            TestContext.Current.TestOutputHelper?.WriteLine($"Scaled to {Desktop.Dpi / 96.0:P0}");
            await Task.Delay(1500);
            await CoversTheScreen(1920, 1080);
            InstalledApp.SplashWindow!.Press("Dismiss");
            await SplashGone();

            // And from the start.
            welcome.Press("TestButton");
            await Splash();
            await CoversTheScreen(1920, 1080);
            await Task.Delay(700);
            Desktop.Screenshot("splash-scaled");
            InstalledApp.SplashWindow!.Press("Dismiss");
            await SplashGone();
        }
        finally
        {
            Desktop.Scale(0);
            Desktop.Resize(size.Width, size.Height);
        }
    }

    private static Task CoversTheScreen(int width, int height) =>
        Desktop.WaitUntil($"splash of {width} × {height}", () =>
            InstalledApp.SplashWindow?.Current.BoundingRectangle is { X: 0, Y: 0 } bounds
            && bounds.Width == width && bounds.Height == height, 5);

    [Fact(Timeout = 240_000)]
    public async Task ShowsTheDayBesideTheClock()
    {
        app.SetCalendar(InstalledApp.Event("Planning & more", In(3600)));
        await InstalledApp.StartFresh(isDark: true);
        await InstalledApp.AddCalendar();
        var icon = await Desktop.WaitFor("icon beside the clock", () => Desktop.TrayIcon("Planning & more"), 30);
        icon.Click(isRight: true);
        var menu = await Desktop.WaitFor("menu", () => AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.NameProperty, "Show a test splash"),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem))), 5);
        await Task.Delay(300);
        Desktop.Screenshot("menu");
        menu.Click();
        var splash = await Splash(5);
        splash.Press("Dismiss");
        await SplashGone();
    }

    [Fact(Timeout = 240_000)]
    public async Task IsLightWhenIdle()
    {
        app.SetCalendar(InstalledApp.Event("Planning", In(3600)));
        await InstalledApp.StartFresh();
        await InstalledApp.AddCalendar();
        // Once it has started and looked for an update.
        await Task.Delay(40_000);
        using var process = Assert.Single(InstalledApp.Running);
        var before = process.TotalProcessorTime;
        await Task.Delay(30_000);
        process.Refresh();
        var busy = (process.TotalProcessorTime - before).TotalSeconds / 30;
        TestContext.Current.TestOutputHelper?.WriteLine($"Idle: {busy:P2} of a core, {process.PrivateMemorySize64 / 1e6:0} MB");
        Assert.InRange(busy, 0, 0.02);
    }

    [Fact(Timeout = 240_000)]
    public async Task UninstallsWithoutATrace()
    {
        app.SetCalendar();
        await InstalledApp.StartFresh();
        await InstalledApp.AddCalendar();
        // _?= keeps the uninstaller from copying itself elsewhere, so it can be waited for.
        using (var process = Process.Start(Path.Combine(InstalledApp.Folder, "Uninstall.exe"), $"/S _?={InstalledApp.Folder}"))
            await process.WaitForExitAsync();
        Assert.Empty(InstalledApp.Running);
        Assert.False(File.Exists(InstalledApp.Program));
        Assert.False(Directory.Exists(InstalledApp.Roaming));
        Assert.Null(Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Jumpscare"));
        await InstalledApp.Install(InstalledApp.SetupFile("release.exe"));
    }

    /// <summary>Covers the screen, stays on top and keeps what's typed.</summary>
    private sealed class FullScreenApp : IDisposable
    {
        private Forms.Form form = null!;
        private Forms.TextBox box = null!;

        public nint Handle { get; private set; }
        public string Text => form.Invoke(() => box.Text);

        public FullScreenApp()
        {
            using var isShown = new ManualResetEventSlim();
            // Made on its own thread too, or the test would wait for a message loop it doesn't have.
            var thread = new Thread(() =>
            {
                box = new Forms.TextBox { Dock = Forms.DockStyle.Fill, Multiline = true };
                form = new Forms.Form
                {
                    FormBorderStyle = Forms.FormBorderStyle.None,
                    WindowState = Forms.FormWindowState.Maximized,
                    TopMost = true,
                    Controls = { box },
                };
                form.Shown += (_, _) =>
                {
                    Handle = form.Handle;
                    isShown.Set();
                };
                Forms.Application.Run(form);
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            isShown.Wait();
        }

        public void TakeKeyboard()
        {
            AutomationElement.FromHandle(Handle).Click();
            form.Invoke(form.Activate);
        }

        public void Dispose() => form.Invoke(form.Close);
    }
}
