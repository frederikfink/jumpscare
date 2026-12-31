# Jumpscare

**Goal**: "my own simple version" of In Your Face, "a pure mac app": a splash screen
1 minute before a meeting, "adjustable to 1 minute 5 minute or custom".
**Look**: "much more simple mac like, black and white", with a "#f00 red accent".
**Bar**: smallest working version, for one person on one Mac.

## Decisions

- **D1. Meetings come from the Mac's Calendar app (EventKit).**
  No extra scope · ≈14 files · easy to undo
- **D2. The splash has Join, Snooze (1 minute) and Dismiss.** Return joins, Esc
  dismisses. Join finds Meet, Zoom and Teams links, and is hidden without one.
  Adds link detection · ≈2 files · easy to undo
- **D3. One lead time for all meetings: 1, 5 or custom minutes.**
  No extra scope · 1 file · easy to undo
- **D4. Menu bar only, no Dock icon, covering every display.**
  No extra scope · 2 files · easy to undo
- **D5. Choose calendars, open at login, "Show a test splash".** The menu warns while
  opening at login is off, with an item that turns it on.
  Adds two settings and two menu items · 3 files · easy to undo
- **D6. Skip all-day, cancelled and declined events. Show during screen sharing.**
  No extra scope · 1 file · easy to undo
- **D7. Meetings starting together share one splash.**
  No extra scope · 2 files · easy to undo
- **D8. After sleep, still show up to 5 minutes into a meeting.**
  No extra scope · 1 file · easy to undo
- **D9. Ignore keys for the splash's first second**, so typing elsewhere can't join a
  meeting by accident.
  Adds a short delay · 1 file · easy to undo
- **D10. Ad hoc signing with a fixed designated requirement, no certificate.** If macOS
  still asks for calendar access after a rebuild, use a local certificate instead.
  No extra scope · 1 file · easy to undo
- **D11. Swift package built with the Command Line Tools, in ~/dev/jumpscare.**
  No extra scope · 2 files · easy to undo
- **D12. A README and this plan.**
  Adds 2 docs · 2 files · easy to undo
- **D13. The splash is black and white, modern and quiet.** White text on black in dark
  mode, black on white in light mode, at 85% over the blurred desktop. Left aligned,
  regular weight, system font, pill buttons. The countdown is #f00 red, the only color
  besides the logo on Join.
  It fades in and out in a quarter of a second, and the text rises slightly unless Reduce Motion is on. It shows
  the title, the start time with a countdown, and the buttons, nothing else. The menu and
  settings are standard macOS controls.
  No extra scope · 2 files · easy to undo
- **D14. Choose the menu bar icon from eight SF Symbols and the app icon's burst, default
  or filled.** The filled calendar is calendar.circle.fill, since Apple has no calendar.fill.
  The burst takes the menu bar's color, so its dot isn't red there.
  Adds two settings · 4 files · easy to undo
- **D15. The app icon is a flinch: uneven white lines bursting from a #f00 dot, on
  black.** A script draws it during the build.
  Adds a drawing script · 3 files · easy to undo
- **D16. A welcome window on the first launch: allow calendar access, connect an account,
  open at login, try a test splash.** It counts as the first launch until macOS has asked
  about calendar access, so nothing is stored. Signing in to Google goes through the Mac's
  Internet Accounts, so there's no Google app to register.
  Adds one window and an account button in the settings and menu · 6 files · easy to undo
- **D17. Join names its service, shows its logo, and opens Zoom and Teams straight in their
  app when it's installed.** Only link formats with a source are converted; the rest open in
  the browser. Google allows its icon on such a button. Microsoft doesn't, so Teams and Zoom
  show the installed app's own icon, or none.
  Adds one file and Google's icon · 4 files · easy to undo
- **D18. The app updates itself with Sparkle, from GitHub releases.** It installs when no
  meeting is near, no snooze is running and no window is open. Updates and their feed are
  signed with our own key, and the app with our own certificate, so calendar access survives
  updates without Apple's $99 a year. `scripts/make-keys.sh` made both, in
  `~/.config/jumpscare-release`. Losing them means everyone downloads once by hand.
  Adds Sparkle, three signing scripts and one setting · 12 files · hard to undo once
  released
- **D19. One command releases a version.** `make release` tests, builds and checks the
  signatures, then asks before publishing, since a release installs itself for everyone. It
  ends by comparing the public download and update feed with what was built.
  Adds one script · 4 files · easy to undo

### Windows

Frederik asked for "windows also" on 2026-12-30 and went to bed, so the agent made these
choices. Everything not listed follows the decisions above.

- **D20. A separate app in C# and WPF, in `windows/`.** Swift has no toolkit for Windows
  windows, and the code to share is about 150 lines of rules. `windows/Core` holds those
  rules with the same tests as the Mac's.
  Adds a second app · easy to undo until released
- **D21. Meetings come from a calendar's private iCal link.** Windows has no calendar that a
  plain download can read, and signing in to Google needs a registered Google app. The link
  is encrypted for the Windows user and fetched every 5 minutes. Replaces D1 there.
  Easy to add to
- **D22. A declined meeting is recognized by the email in Google's link.** Other links don't
  say whose calendar it is, so there a declined meeting still shows.
- **D23. The splash is 96% opaque without a blur.** Windows only blurs behind a window that
  has the keyboard. Teams and Zoom show no logo on Join.
- **D24. One icon beside the clock, no choice of eight.** SF Symbols are Apple's. The next
  meeting shows when you point at it, since Windows has no text there.
- **D25. The update feed is signed with the Mac's `update.key`.** The signed part holds the
  download's hash. So there's no second key to back up. Hard to undo once released
- **D26. An installer for one user, without administrator rights, with .NET inside.** 50 MB
  to download, for Intel. Windows 11 on ARM runs it too.
- **D27. One release has the files of both apps**, since installed apps look for updates in
  the latest release.

## Checks

- With a lead of 1, 5 and 3 minutes, a test event's splash appears at that time.
- It covers both displays, and appears over another app in full screen.
- The only colors the splash adds are the red countdown and the logo on Join, and it follows light and dark mode.
- Join opens the event's Meet, Zoom or Teams link. Without a link there is no Join.
- Snooze brings the splash back after 1 minute. Dismiss keeps it away.
- Return pressed in the first second does nothing.
- All-day, cancelled, declined and unticked-calendar events show no splash.
- Moving an event in Calendar moves its splash.
- Two events at 10:00 give one splash listing both.
- Waking 2 minutes into a meeting shows it. Waking 6 minutes in doesn't.
- After a rebuild and reinstall, macOS doesn't ask for calendar access again.
- The app opens after logging out and in.
- An older version updates itself and reopens. A changed download, an edited feed and
  another key are refused.

**Test seams**: one pure function from events, settings and the current time to the next
splash, and one from an event's text to its meeting link.

## For architect

- How the scheduler handles sleep, wake, calendar changes and snooze.
- How the splash window takes the keyboard and sits above full-screen apps.

## Not in scope

- **Signing in to Google directly**: Calendar already syncs it. Revisit when late
  syncing makes you miss a meeting.
- **App Store release or notarizing**: both need Apple's $99 a year. Revisit when people
  give up at the macOS warning.
- **Sounds**: the splash is hard to miss. Revisit when you miss one away from the screen.
- **Lead times per meeting**: one setting covers the request. Revisit when some
  meetings need more preparation.
- **Hiding during screen sharing**: revisit when a title shows to the wrong people.
- **Themes and colors**: the look is black and white with one red. Revisit when you want to choose.

**Milestones**: none, this ships in one step.
