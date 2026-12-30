using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Win32;

namespace Jumpscare;

public static class MeetingOpener
{
    /// <summary>Opens the app if it's installed, otherwise the link in the browser.</summary>
    public static void Open(Uri link)
    {
        if (MeetingServices.AppLink(link) is { } appLink && HasApp(appLink) && Start(appLink)) return;
        OpenPage(link);
    }

    public static void OpenPage(Uri link) => Start(link.AbsoluteUri);

    private static bool HasApp(string appLink)
    {
        using var scheme = Registry.ClassesRoot.OpenSubKey(appLink[..appLink.IndexOf(':')]);
        return scheme?.GetValue("URL Protocol") is not null;
    }

    private static bool Start(string link)
    {
        try
        {
            Process.Start(new ProcessStartInfo(link) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
