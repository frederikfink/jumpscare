using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Jumpscare;

/// <summary>The icon beside the clock, and its menu.</summary>
public sealed partial class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon icon = new();
    private readonly CalendarStore calendars;
    private readonly Preferences preferences;
    private readonly AlertScheduler scheduler;
    private readonly Updater updater;
    private readonly Action showSettings;
    private readonly Action quit;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly UserPreferenceChangedEventHandler onThemeChanged;

    public TrayIcon(
        CalendarStore calendars, Preferences preferences, AlertScheduler scheduler, Updater updater,
        Action showSettings, Action quit)
    {
        this.calendars = calendars;
        this.preferences = preferences;
        this.scheduler = scheduler;
        this.updater = updater;
        this.showSettings = showSettings;
        this.quit = quit;

        icon.ContextMenuStrip = new Forms.ContextMenuStrip { ShowImageMargin = false };
        icon.ContextMenuStrip.Opening += (_, e) =>
        {
            FillMenu(icon.ContextMenuStrip.Items);
            // It starts out cancelled, because the menu was empty.
            e.Cancel = false;
        };
        icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) showSettings();
        };
        var dispatcher = Dispatcher.CurrentDispatcher;
        onThemeChanged = (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General) dispatcher.BeginInvoke(Draw);
        };
        SystemEvents.UserPreferenceChanged += onThemeChanged;
        timer.Tick += (_, _) => ShowNextMeeting();
        timer.Start();
        calendars.Changed += ShowNextMeeting;
        preferences.Changed += ShowNextMeeting;
        Draw();
        ShowNextMeeting();
        icon.Visible = true;
    }

    public void Dispose()
    {
        SystemEvents.UserPreferenceChanged -= onThemeChanged;
        timer.Stop();
        // Otherwise the icon stays until the pointer passes over it.
        icon.Visible = false;
        icon.Dispose();
    }

    private IEnumerable<Meeting> Today =>
        calendars.Meetings.Where(meeting =>
            meeting.Id.Start > DateTimeOffset.Now && meeting.Id.Start.LocalDateTime.Date == DateTime.Today);

    private void ShowNextMeeting()
    {
        var text = Today.FirstOrDefault() is { } next ? Line(next) : "Jumpscare";
        // Windows doesn't take more.
        icon.Text = text.Length > 127 ? text[..126] + "…" : text;
    }

    private void FillMenu(Forms.ToolStripItemCollection items)
    {
        items.Clear();
        if (preferences.Calendars.Count == 0)
        {
            items.Add("Add a calendar…", null, (_, _) => showSettings());
        }
        else
        {
            items.Add(Label("Today"));
            var today = Today.ToList();
            if (today.Count == 0) items.Add(Label("No more meetings"));
            foreach (var meeting in today) items.Add(Label(Line(meeting)));
            if (preferences.Calendars.Any(calendar => calendars.Problem(calendar.Link) is not null))
                items.Add("A calendar has a problem…", null, (_, _) => showSettings());
        }
        if (!preferences.OpensAtLogin)
        {
            items.Add(new Forms.ToolStripSeparator());
            items.Add(Label("Won't open after a restart"));
            items.Add("Turn on Open at login", null, (_, _) => preferences.OpensAtLogin = true);
        }
        items.Add(new Forms.ToolStripSeparator());
        items.Add("Show a test splash", null, (_, _) => scheduler.ShowTestSplash());
        items.Add("Settings…", null, (_, _) => showSettings());
        items.Add("Check for updates…", null, async (_, _) => await updater.CheckNow());
        items.Add(new Forms.ToolStripSeparator());
        items.Add("Quit", null, (_, _) => quit());
    }

    private static string Line(Meeting meeting) => $"{meeting.Id.Start.LocalDateTime:t}  {meeting.Title}";

    /// <summary>An ampersand would underline the letter after it.</summary>
    private static Forms.ToolStripMenuItem Label(string text) => new(text.Replace("&", "&&")) { Enabled = false };

    /// <summary>
    /// The app icon's burst with eight lines instead of twelve, which blur together at this
    /// size, in the color that shows on the taskbar.
    /// </summary>
    private void Draw()
    {
        var size = Forms.SystemInformation.SmallIconSize;
        using var bitmap = new Bitmap(size.Width, size.Height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            var color = Theme.IsTaskbarDark ? Color.White : Color.Black;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.TranslateTransform(size.Width / 2f, size.Height / 2f);
            graphics.ScaleTransform(size.Width / 16.4f, size.Height / 16.4f);
            using var brush = new SolidBrush(color);
            using var pen = new Pen(color, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.FillEllipse(brush, -1.5f, -1.5f, 3, 3);
            foreach (var lineEnd in new[] { 7.4f, 5.6f, 6.6f, 5.2f, 7.2f, 5.8f, 7f, 5.2f })
            {
                graphics.DrawLine(pen, 0, -4, 0, -lineEnd);
                graphics.RotateTransform(45);
            }
        }
        var old = icon.Icon;
        var handle = bitmap.GetHicon();
        // A copy that owns its handle, since an icon made from one doesn't free it.
        using (var borrowed = Icon.FromHandle(handle)) icon.Icon = (Icon)borrowed.Clone();
        old?.Dispose();
        DestroyIcon(handle);
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(nint icon);
}
