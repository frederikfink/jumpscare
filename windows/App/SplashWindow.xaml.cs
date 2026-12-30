using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Jumpscare;

/// <summary>Covers one display.</summary>
public partial class SplashWindow : Window
{
    private static readonly Duration Fade = TimeSpan.FromSeconds(0.25);

    private readonly Splash splash;
    private readonly Action<SplashAction> act;
    private readonly Action<KeyEventArgs> onKeyDown;
    private readonly List<Run> countdowns = [];
    private readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromSeconds(0.2) };
    private bool mayClose;

    /// <summary>In the display's own pixels, which differ from WPF's when it's scaled.</summary>
    public System.Drawing.Rectangle Bounds { get; }

    public SplashWindow(
        Splash splash, System.Drawing.Rectangle bounds, Action<SplashAction> act, Action<KeyEventArgs> onKeyDown)
    {
        this.splash = splash;
        this.act = act;
        this.onKeyDown = onKeyDown;
        Bounds = bounds;
        Theme.Apply(this);
        InitializeComponent();
        Build();
        clock.Tick += (_, _) => ShowCountdown();
        clock.Start();
        ShowCountdown();
    }

    public void FadeIn()
    {
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Fade));
        if (!SystemParameters.ClientAreaAnimation) return;
        var rise = new TranslateTransform();
        Body.RenderTransform = rise;
        rise.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(16, 0, TimeSpan.FromSeconds(0.45)) { EasingFunction = new CubicEase() });
    }

    public void FadeOut()
    {
        IsHitTestVisible = false;
        var animation = new DoubleAnimation(0, Fade);
        animation.Completed += (_, _) => CloseNow();
        BeginAnimation(OpacityProperty, animation);
    }

    public void CloseNow()
    {
        mayClose = true;
        clock.Stop();
        Close();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        // Left out of Alt+Tab.
        SetWindowLongPtr(handle, ExtendedStyle, GetWindowLongPtr(handle, ExtendedStyle) | ToolWindow);
        // Twice, since moving to a display with other scaling makes Windows resize the window.
        for (var i = 0; i < 2; i++)
            SetWindowPos(handle, AboveOthers, Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height, NoActivate);
    }

    /// <summary>Alt+F4 was meant for the app behind the splash.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = !mayClose;
        base.OnClosing(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        onKeyDown(e);
    }

    private void Snooze(object sender, RoutedEventArgs e) => act(new SplashAction.Snooze());

    private void Dismiss(object sender, RoutedEventArgs e) => act(new SplashAction.Dismiss());

    private void Build()
    {
        if (splash.Meetings is [var only])
        {
            MeetingList.Children.Add(Details(only, titleSize: 72, timeSize: 28));
            if (JoinButton(only) is { } button)
            {
                button.Margin = new Thickness(0, 0, 14, 0);
                Buttons.Children.Insert(0, button);
            }
            return;
        }
        foreach (var meeting in splash.Meetings)
        {
            var row = new DockPanel { Width = 760, Margin = new Thickness(0, MeetingList.Children.Count == 0 ? 0 : 32, 0, 0) };
            if (JoinButton(meeting) is { } button)
            {
                button.Margin = new Thickness(48, 0, 0, 0);
                button.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(button, Dock.Right);
                row.Children.Add(button);
            }
            row.Children.Add(Details(meeting, titleSize: 40, timeSize: 22));
            MeetingList.Children.Add(row);
        }
    }

    private StackPanel Details(Meeting meeting, double titleSize, double timeSize)
    {
        var title = new TextBlock
        {
            Text = meeting.Title,
            // A long title gets smaller, then cut off after two lines.
            FontSize = meeting.Title.Length > 60 ? titleSize * 0.6 : titleSize,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        title.LineHeight = title.FontSize * 1.2;
        title.MaxHeight = title.LineHeight * 2;

        var time = new TextBlock { FontSize = timeSize, Margin = new Thickness(0, titleSize / 6, 0, 0) };
        Typography.SetNumeralAlignment(time, FontNumeralAlignment.Tabular);
        var start = new Run($"{splash.Start.LocalDateTime:t} · ");
        start.SetResourceReference(TextElement.ForegroundProperty, "Dim");
        // #f00, the splash's only color.
        var countdown = new Run { Foreground = Brushes.Red };
        countdowns.Add(countdown);
        time.Inlines.AddRange(new Inline[] { start, countdown });
        return new StackPanel { Children = { title, time } };
    }

    private Button? JoinButton(Meeting meeting)
    {
        if (meeting.Link is not { } link) return null;
        var service = MeetingServices.Of(link);
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        // Google allows its icon on a button like this. Microsoft doesn't, and Zoom doesn't say.
        if (service == MeetingService.Meet)
        {
            content.Children.Add(new Image
            {
                Source = new BitmapImage(new Uri("pack://application:,,,/meet.png")),
                Height = 32,
                Margin = new Thickness(0, -4, 10, -4),
            });
        }
        content.Children.Add(new TextBlock { Text = $"Join {service}", VerticalAlignment = VerticalAlignment.Center });
        var button = new Button
        {
            Style = (Style)FindResource("ProminentPill"),
            Focusable = false,
            Content = content,
        };
        AutomationProperties.SetName(button, $"Join {service}");
        button.Click += (_, _) => act(new SplashAction.Join(link));
        return button;
    }

    private void ShowCountdown()
    {
        var text = splash.Countdown(DateTimeOffset.Now);
        foreach (var countdown in countdowns.Where(countdown => countdown.Text != text)) countdown.Text = text;
    }

    private const int ExtendedStyle = -20;
    private const nint ToolWindow = 0x80;
    private const nint AboveOthers = -1;
    private const uint NoActivate = 0x10;

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static partial nint GetWindowLongPtr(nint window, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial nint SetWindowLongPtr(nint window, int index, nint value);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
