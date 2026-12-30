# Jumpscare

A Mac menu bar app that fills every display with a black and white splash before a
meeting starts, with the countdown in red. Join, snooze for a minute, or dismiss it. Return joins, Esc dismisses.

It reads the Mac's own Calendar app, so add your account in System Settings → Internet
Accounts and turn Calendars on. In the app's settings, choose how many minutes before a
meeting it shows, which calendars count, the menu bar icon, and whether it opens at login.

## Build

Needs macOS 15 and Apple's Command Line Tools. Xcode isn't needed.

```sh
make install   # build, copy to /Applications and open
make test
```

The decisions behind it are in [docs/plan.md](docs/plan.md).
