using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Jumpscare;

/// <summary>Moves the keyboard between the splash and whatever was in front of it.</summary>
internal static partial class Keyboards
{
    /// <summary>The window that has the keyboard now.</summary>
    public static nint Current => GetForegroundWindow();

    /// <summary>
    /// Windows only lets the app in front hand over the keyboard. Joining its input for a
    /// moment makes this count as that app. If it still says no, the buttons work by mouse.
    /// </summary>
    public static void Take(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var front = GetForegroundWindow();
        if (front == handle) return;
        var frontThread = front == 0 ? 0 : GetWindowThreadProcessId(front, out _);
        var thisThread = GetCurrentThreadId();
        // Joining an app that is stuck would make the splash stuck too, so it has to answer first.
        var isJoined = frontThread != 0 && frontThread != thisThread
            && SendMessageTimeout(front, message: 0, 0, 0, AbortIfHung, milliseconds: 100, out _) != 0
            && AttachThreadInput(thisThread, frontThread, true);
        SetForegroundWindow(handle);
        if (isJoined) AttachThreadInput(thisThread, frontThread, false);
        window.Activate();
        window.Focus();
    }

    public static void GiveBack(nint window)
    {
        if (IsWindow(window)) SetForegroundWindow(window);
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint window, out uint process);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachThreadInput(uint thread, uint to, [MarshalAs(UnmanagedType.Bool)] bool attach);

    private const uint AbortIfHung = 2;

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
    private static partial nint SendMessageTimeout(
        nint window, uint message, nint first, nint second, uint flags, uint milliseconds, out nint result);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindow(nint window);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();
}
