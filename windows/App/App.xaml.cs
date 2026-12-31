using System.Windows;

namespace Jumpscare;

public partial class App : Application
{
    private const string InstanceName = "Local\\Jumpscare";

    private EventWaitHandle? openSettings;
    private Preferences preferences = null!;
    private CalendarStore calendars = null!;
    private AlertScheduler scheduler = null!;
    private Updater updater = null!;
    private TrayIcon? trayIcon;
    private SettingsWindow? settings;
    private WelcomeWindow? welcome;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Opening it again shows the settings of the copy that's already running.
        openSettings = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName, out var isFirst);
        if (!isFirst)
        {
            openSettings.Set();
            Shutdown();
            return;
        }
        ThreadPool.RegisterWaitForSingleObject(
            openSettings, (_, _) => Dispatcher.BeginInvoke(ShowSettings), null, Timeout.Infinite, executeOnlyOnce: false);

        // For the menu beside the clock. The windows follow Theme.
        System.Windows.Forms.Application.SetColorMode(System.Windows.Forms.SystemColorMode.System);
        preferences = new Preferences();
        calendars = new CalendarStore(preferences);
        scheduler = new AlertScheduler(calendars, preferences);
        updater = new Updater(
            preferences, isQuiet: () => scheduler.IsQuiet && settings is null && welcome is null, quit: Shutdown);
        trayIcon = new TrayIcon(calendars, preferences, scheduler, updater, ShowSettings, quit: Shutdown);
        if (preferences.Calendars.Count == 0) ShowWelcome();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        trayIcon?.Dispose();
        base.OnExit(e);
    }

    private void ShowSettings()
    {
        if (settings is null)
        {
            settings = new SettingsWindow(preferences, calendars);
            settings.Closed += (_, _) => settings = null;
        }
        Show(settings);
    }

    private void ShowWelcome()
    {
        welcome = new WelcomeWindow(preferences, calendars, scheduler.ShowTestSplash);
        welcome.Closed += (_, _) => welcome = null;
        Show(welcome);
    }

    private static void Show(Window window)
    {
        window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
    }
}
