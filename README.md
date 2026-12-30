# Jumpscare

A Mac menu bar app that fills your screen before a meeting starts, so you can't miss it.

![A splash covers the desktop a minute before a meeting, counts down in red, and Join opens the call](docs/demo.png)

- **Fills every display**, above full-screen apps, with the meeting's name and a countdown.
- **Join** opens the Google Meet, Zoom or Teams link. **Snooze** brings the splash back in a
  minute. **Dismiss** closes it. Return joins and Esc dismisses.
- **You choose when it appears**: 1 minute before, 5 minutes before, or a number you pick.
- **Shows your next meeting** in the menu bar.
- **Skips** all-day, cancelled and declined events, and any calendar you turn off.
- **Stays on your Mac**: it reads the Calendar app and sends nothing anywhere.

## Install

You need macOS 15 or later. There's no download yet, so your Mac builds the app itself.

1. Install Apple's Command Line Tools, if you don't have them. You don't need Xcode.

   ```sh
   xcode-select --install
   ```

2. Build Jumpscare and put it in your Applications folder:

   ```sh
   git clone https://github.com/frederikfink/jumpscare.git
   cd jumpscare
   make install
   ```

3. Allow calendar access when macOS asks.
4. Click Jumpscare in the menu bar and choose **Turn on Open at login**, so it's there after
   a restart. **Show a test splash** shows you what to expect.

**No meetings?** Jumpscare reads the Mac's own Calendar app. Add your Google, Microsoft or
iCloud account in System Settings → Internet Accounts and turn on Calendars.

**To update**, run `git pull` and `make install` again. **To uninstall**, quit Jumpscare and
delete it from Applications.

## Good to know

- New events can take a few minutes to appear, because Calendar syncs on its own schedule.
- The app is signed without an Apple developer certificate, using a fixed identity so macOS
  doesn't ask for calendar access after every update. Another app on your Mac could claim
  the same identity and use that access. To avoid this, remove
  `--requirements '=designated => identifier "$(ID)"'` from the [Makefile](Makefile), and
  macOS will ask again after each update.

## Development

It's a small Swift package with no dependencies.

```sh
make app    # build into .build/Jumpscare.app
make test
```

The decisions behind it are in [docs/plan.md](docs/plan.md).
