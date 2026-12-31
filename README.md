# Jumpscare

An app for Mac and Windows that fills your screen before a meeting starts, so you can't miss it.

![A splash covers the desktop a minute before a meeting, counts down in red, and Join opens the call](docs/demo.png)

- **Fills every display**, above full-screen apps, with the meeting's name and a countdown.
- **Join** opens the Google Meet, Zoom or Teams meeting. Zoom and Teams open straight in
  their app if you have it. **Snooze** brings the splash back in a minute. **Dismiss** closes it. Return joins and Esc dismisses.
- **You choose when it appears**: 1 minute before, 5 minutes before, or a number you pick.
- **Shows your next meeting** in the menu bar, or on Windows when you point at its icon.
- **Skips** all-day, cancelled and declined events, and any calendar you turn off. On Windows,
  it can only tell that you declined in a Google calendar.
- **Updates itself**, and never while a meeting is near.
- **Keeps your meetings to yourself**: on a Mac it reads the Calendar app, and on Windows it
  fetches your calendar straight from Google or Microsoft. Apart from that, it only goes
  online to ask GitHub for a newer version.

## Install on a Mac

**[Download Jumpscare.dmg](https://github.com/frederikfink/jumpscare/releases/latest/download/Jumpscare.dmg)**
for macOS 15 or later, on Apple silicon or Intel.

1. Open the download and drag Jumpscare to Applications.
2. Open Jumpscare. macOS blocks it the first time, because it isn't registered with Apple,
   which costs $99 a year. Close that message.
3. Go to System Settings → Privacy & Security, scroll down and click **Open Anyway**.
4. Follow the welcome window: allow calendar access, add your Google account and turn on
   Open at login. **Show a test splash** shows you what to expect.

Your Mac does the signing in, so Jumpscare never sees your password. Microsoft and iCloud
calendars work too. To add another account later, choose **Add Google account…** in
Jumpscare's settings, or go to System Settings → Internet Accounts, and turn on Calendars.

**Updates** install by themselves from version 1.3 on. If you have an older one, download it
again and replace the one in Applications. To be asked first, turn off **Update
automatically** in the settings. **To uninstall**, quit Jumpscare and delete it from
Applications.

New events can take a few minutes to appear, because Calendar syncs on its own schedule.

## Install on Windows

**[Download Jumpscare-Setup.exe](https://github.com/frederikfink/jumpscare/releases/latest/download/Jumpscare-Setup.exe)**
for Windows 10 or 11.

1. Open the download. Windows warns about it the first time, because it isn't signed with a
   paid certificate. Click **More info**, then **Run anyway**.
2. Paste your calendar's private link in the welcome window:
   - **Google**: open [Calendar's settings](https://calendar.google.com/calendar/r/settings) on
     a computer, choose your calendar on the left, and copy **Secret address in iCal format**.
   - **Outlook**: on the web, go to Settings → Calendar → Shared calendars, publish your
     calendar with all details, and copy the **ICS** link.
3. Turn on Open at login, and try **Show a test splash**.

Anyone with that link can read your calendar, so treat it like a password. Jumpscare stores
it encrypted for your Windows user. If it gets out, reset it in the same place. A work or
school account can have these links turned off, and then only your admin can turn them on.

Jumpscare fetches your calendar every 5 minutes, so a meeting booked at the last moment can
be missed. Its icon sits beside the clock, perhaps behind the **^**. Updates install by
themselves. **To uninstall**, use Settings → Apps.

## Build it yourself

An app your own Mac builds isn't blocked. You need Apple's Command Line Tools
(`xcode-select --install`), but not Xcode.

```sh
git clone https://github.com/frederikfink/jumpscare.git
cd jumpscare
make install
```

This signs the app with a fixed identity, so macOS doesn't ask for calendar access after
every build. Another app on your Mac could claim that identity and use the access. To avoid
this, run `make install REQUIREMENTS=` instead. The download isn't signed this way.

Your own build also updates itself to the next release, unless you turn that off.

## Development

The Mac app is a small Swift package. Its only dependency is [Sparkle](https://sparkle-project.org),
which installs the updates.

```sh
make app    # build into .build/Jumpscare.app
make dmg    # build the download, .build/Jumpscare.dmg (needs Python 3.11 and the release keys)
make test      # both apps (needs brew install dotnet)
make windows   # build the Windows download (needs brew install dotnet makensis)
make release VERSION=1.4 NOTES=notes.md   # test, build, ask, publish and check
```

The Windows app is in [windows](windows), in C# with WPF. A Mac can build it and test its
rules, and GitHub then uses the result on real Windows for every pull request.

The decisions behind it are in [docs/plan.md](docs/plan.md).

## License

[MIT](LICENSE), except the Google Meet icon, which belongs to Google.
