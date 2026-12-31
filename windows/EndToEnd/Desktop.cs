using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using Forms = System.Windows.Forms;

namespace Jumpscare.EndToEnd;

/// <summary>What a person does and sees: windows, clicks, keys and screenshots.</summary>
internal static partial class Desktop
{
    public static async Task<T> WaitFor<T>(string what, Func<T?> find, double seconds = 20) where T : class
    {
        var end = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < end)
        {
            try
            {
                if (find() is { } found) return found;
            }
            catch (ElementNotAvailableException)
            {
                // It changed while being read.
            }
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
        Screenshot("failed");
        throw new TimeoutException($"No {what} within {seconds} s");
    }

    public static Task WaitUntil(string what, Func<bool> isTrue, double seconds = 20) =>
        WaitFor(what, () => isTrue() ? "yes" : null, seconds);

    public static AutomationElement? Window(string title) =>
        AutomationElement.RootElement.FindFirst(
            TreeScope.Children, new PropertyCondition(AutomationElement.NameProperty, title));

    public static AutomationElement? Find(this AutomationElement parent, string name) =>
        parent.FindFirst(TreeScope.Descendants, new OrCondition(
            new PropertyCondition(AutomationElement.AutomationIdProperty, name),
            new PropertyCondition(AutomationElement.NameProperty, name)));

    public static string Texts(this AutomationElement parent) =>
        string.Join(" | ", parent
            .FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
            .Cast<AutomationElement>().Select(text => text.Current.Name));

    public static void Press(this AutomationElement parent, string name)
    {
        var element = parent.Find(name) ?? throw new InvalidOperationException($"No {name} in: {parent.Texts()}");
        if (element.TryGetCurrentPattern(InvokePattern.Pattern, out var invoke)) ((InvokePattern)invoke).Invoke();
        else if (element.TryGetCurrentPattern(TogglePattern.Pattern, out var toggle)) ((TogglePattern)toggle).Toggle();
        else ((SelectionItemPattern)element.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    }

    public static async Task Type(this AutomationElement parent, string name, string text)
    {
        var box = await WaitFor(name, () => parent.Find(name), 5);
        ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(text);
    }

    /// <summary>A real click with the pointer, in the middle of an element.</summary>
    public static void Click(this AutomationElement element, bool isRight = false)
    {
        var bounds = element.Current.BoundingRectangle;
        SetCursorPos((int)(bounds.X + bounds.Width / 2), (int)(bounds.Y + bounds.Height / 2));
        mouse_event(isRight ? 8u : 2u, 0, 0, 0, 0);
        mouse_event(isRight ? 16u : 4u, 0, 0, 0, 0);
    }

    /// <summary>The app's icon, by what it says when pointed at. Opens the hidden icons to find it.</summary>
    public static AutomationElement? TrayIcon(string text)
    {
        var buttons = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
        var trays = AutomationElement.RootElement.FindAll(TreeScope.Children, Condition.TrueCondition)
            .Cast<AutomationElement>()
            .Where(window => window.Current.ClassName is "Shell_TrayWnd" or "TopLevelWindowForOverflowXamlIsland" or "NotifyIconOverflowWindow")
            .SelectMany(window => window.FindAll(TreeScope.Descendants, buttons).Cast<AutomationElement>())
            .ToList();
        var icon = trays.Find(button =>
            button.Current.Name.Contains(text) && !button.Current.IsOffscreen && button.Current.BoundingRectangle.Width > 0);
        if (icon is null)
        {
            trays.Find(button => button.Current.Name.Contains("Show Hidden Icons", StringComparison.OrdinalIgnoreCase))?.Click();
            Thread.Sleep(700);
        }
        return icon;
    }

    /// <summary>Real key presses, which go to whichever window has the keyboard.</summary>
    public static void PressKeys(params byte[] keys)
    {
        foreach (var key in keys)
        {
            keybd_event(key, 0, 0, 0);
            keybd_event(key, 0, 2, 0);
        }
    }

    public static nint Front => GetForegroundWindow();

    public static nint TopWindowAt(int x, int y) => GetAncestor(WindowFromPoint(new Point(x, y)), 2);

    public static Rectangle Screen => Forms.Screen.PrimaryScreen!.Bounds;

    public static void Screenshot(string name)
    {
        var folder = Environment.GetEnvironmentVariable("SCREENSHOTS") ?? "screenshots";
        Directory.CreateDirectory(folder);
        using var bitmap = new Bitmap(Screen.Width, Screen.Height);
        using (var graphics = Graphics.FromImage(bitmap)) graphics.CopyFromScreen(Point.Empty, Point.Empty, bitmap.Size);
        bitmap.Save(Path.Combine(folder, $"{name}.png"), ImageFormat.Png);
    }

    /// <summary>Returns false if the display doesn't have this size.</summary>
    public static bool Resize(int width, int height)
    {
        var mode = new DisplayMode { Size = (ushort)Marshal.SizeOf<DisplayMode>() };
        if (!EnumDisplaySettings(null, -1, ref mode)) return false;
        (mode.Width, mode.Height) = (width, height);
        mode.Fields = 0x80000 | 0x100000;
        return ChangeDisplaySettings(ref mode, 0) == 0;
    }

    public static uint Dpi
    {
        get
        {
            Marshal.ThrowExceptionForHR(GetDpiForMonitor(MonitorFromPoint(default, 1), 0, out var dpi, out _));
            return dpi;
        }
    }

    /// <summary>
    /// Steps above the recommended size, as in Settings → Display → Scale. Windows has no
    /// documented call for it, and this is what Settings itself uses.
    /// </summary>
    public static bool Scale(int steps)
    {
        const uint onlyActive = 2;
        if (GetDisplayConfigBufferSizes(onlyActive, out var paths, out var modes) != 0) return false;
        var path = new byte[paths * 72];
        if (QueryDisplayConfig(onlyActive, ref paths, path, ref modes, new byte[modes * 64], 0) != 0) return false;
        // A path starts with the display's adapter and number, which the request repeats.
        var request = new byte[24];
        BitConverter.GetBytes(-4).CopyTo(request, 0);
        BitConverter.GetBytes(request.Length).CopyTo(request, 4);
        path.AsSpan(0, 12).CopyTo(request.AsSpan(8));
        BitConverter.GetBytes(steps).CopyTo(request, 20);
        return DisplayConfigSetDeviceInfo(request) == 0;
    }

    [LibraryImport("user32.dll")]
    private static partial int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);

    [LibraryImport("user32.dll")]
    private static partial int QueryDisplayConfig(uint flags, ref uint paths, [Out] byte[] path, ref uint modes, [Out] byte[] mode, nint topology);

    [LibraryImport("user32.dll")]
    private static partial int DisplayConfigSetDeviceInfo(byte[] request);

    [LibraryImport("shcore.dll")]
    private static partial int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(Point point, uint flags);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        public ushort SpecVersion, DriverVersion, Size, DriverExtra;
        public uint Fields;
        public int X, Y, Orientation, FixedOutput;
        public short Color, Duplex, YResolution, TTOption, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
        public ushort LogPixels;
        public uint BitsPerPel;
        public int Width, Height;
        public uint Flags, Frequency, IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string? device, int mode, ref DisplayMode result);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettings(ref DisplayMode mode, uint flags);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(Point point);

    [LibraryImport("user32.dll")]
    private static partial nint GetAncestor(nint window, uint kind);

    [LibraryImport("user32.dll")]
    private static partial void keybd_event(byte key, byte scan, uint flags, nuint extra);

    [LibraryImport("user32.dll")]
    private static partial void mouse_event(uint flags, uint x, uint y, uint data, nuint extra);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetCursorPos(int x, int y);
}
