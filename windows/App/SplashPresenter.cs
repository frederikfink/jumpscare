using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Jumpscare;

public abstract record SplashAction
{
    public sealed record Join(Uri Link) : SplashAction;
    public sealed record Snooze : SplashAction;
    public sealed record Dismiss : SplashAction;
}

/// <summary>Owns the windows: every display, above full-screen apps, keyboard, first-second guard.</summary>
public sealed class SplashPresenter
{
    private static readonly TimeSpan Guard = TimeSpan.FromSeconds(1);

    private readonly Action<SplashAction, Splash> onAction;
    private readonly Stopwatch visible = new();
    private List<SplashWindow> windows = [];
    private Splash? splash;
    private nint windowBehind;

    public SplashPresenter(Action<SplashAction, Splash> onAction)
    {
        this.onAction = onAction;
        var dispatcher = Dispatcher.CurrentDispatcher;
        SystemEvents.DisplaySettingsChanged += (_, _) => dispatcher.BeginInvoke(Rebuild);
    }

    /// <summary>Safe to call every second. Null takes the splash down.</summary>
    public void Present(Splash? next)
    {
        if (next == splash) return;
        // An edited title keeps the running guard. A new splash starts its own.
        if (next?.Start != splash?.Start) visible.Restart();
        var wasShowing = splash is not null;
        splash = next;
        if (next is null)
        {
            foreach (var window in windows) window.FadeOut();
            windows = [];
        }
        else
        {
            if (!wasShowing) windowBehind = Keyboards.Current;
            Rebuild();
            if (!wasShowing) windows.ForEach(window => window.FadeIn());
        }
    }

    private void Rebuild()
    {
        var old = windows;
        windows = [];
        if (splash is { } current)
        {
            windows = [.. Forms.Screen.AllScreens.Select(screen =>
                new SplashWindow(current, screen.Bounds, action => Act(action, current), KeyDown))];
            windows.ForEach(window => window.Show());
            var pointer = Forms.Cursor.Position;
            Keyboards.Take(windows.Find(window => window.Bounds.Contains(pointer)) ?? windows[0]);
        }
        // Afterwards, so the desktop never shows in between.
        old.ForEach(window => window.CloseNow());
    }

    private void Act(SplashAction action, Splash current)
    {
        // Join leaves the keyboard to the meeting. Otherwise typing goes on where it was.
        if (action is not SplashAction.Join) Keyboards.GiveBack(windowBehind);
        onAction(action, current);
    }

    private void KeyDown(KeyEventArgs key)
    {
        // Someone typing when the splash appears must not join or dismiss by accident.
        if (splash is not { } current || key.IsRepeat || visible.Elapsed < Guard) return;
        switch (key.Key)
        {
            case Key.Enter:
                if (current.Meetings.Select(meeting => meeting.Link).OfType<Uri>().FirstOrDefault() is { } link)
                    Act(new SplashAction.Join(link), current);
                break;
            case Key.Escape:
                Act(new SplashAction.Dismiss(), current);
                break;
        }
    }
}
