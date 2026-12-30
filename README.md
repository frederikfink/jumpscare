# Jumpscare

A Mac menu bar app that fills your screen before a meeting starts, so you can't miss it.

![A splash covers the desktop a minute before a meeting, counts down in red, and Join opens the call](docs/demo.png)

- **Fills every display**, above full-screen apps, with the meeting's name and a countdown.
- **Join** opens the Google Meet, Zoom or Teams meeting. Zoom and Teams open straight in
  their app if you have it. **Snooze** brings the splash back in a minute. **Dismiss** closes it. Return joins and Esc dismisses.
- **You choose when it appears**: 1 minute before, 5 minutes before, or a number you pick.
- **Shows your next meeting** in the menu bar.
- **Skips** all-day, cancelled and declined events, and any calendar you turn off.
- **Updates itself**, and never while a meeting is near.
- **Keeps your meetings on your Mac**: it reads the Calendar app and sends nothing anywhere.
  It only goes online to ask GitHub for a newer version.

## Install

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

It's a small Swift package. Its only dependency is [Sparkle](https://sparkle-project.org),
which installs the updates.

```sh
make app    # build into .build/Jumpscare.app
make dmg    # build the download, .build/Jumpscare.dmg (needs Python 3.11 and the release keys)
make test
make release VERSION=1.4 NOTES=notes.md   # test, build, ask, publish and check
```

The decisions behind it are in [docs/plan.md](docs/plan.md).

## License

[MIT](LICENSE), except the Google Meet icon, which belongs to Google.
