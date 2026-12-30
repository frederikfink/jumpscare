import SwiftUI

@main struct JumpscareApp: App {
    @State private var calendar: CalendarStore
    @State private var preferences: Preferences
    private let scheduler: AlertScheduler
    private let updater: Updater

    init() {
        let calendar = CalendarStore()
        let preferences = Preferences()
        _calendar = State(initialValue: calendar)
        _preferences = State(initialValue: preferences)
        let scheduler = AlertScheduler(calendar: calendar, preferences: preferences)
        self.scheduler = scheduler
        updater = Updater { scheduler.isQuiet }
    }

    var body: some Scene {
        MenuBarExtra {
            MenuView(
                today: today, calendar: calendar, opensAtLogin: preferences.opensAtLogin,
                preferences: preferences, scheduler: scheduler, updater: updater)
        } label: {
            preferences.menuBarIcon.image(isFilled: preferences.isMenuBarIconFilled)
            if let next = today.first { Text(next.time) }
        }
        Window("Welcome to Jumpscare", id: "welcome") {
            WelcomeView(calendar: calendar, preferences: preferences, showTestSplash: scheduler.showTestSplash)
        }
        .windowStyle(.hiddenTitleBar)
        .windowResizability(.contentSize)
        .restorationBehavior(.disabled)
        .defaultLaunchBehavior(CalendarStore.hasNeverAsked ? .presented : .suppressed)
        Settings { SettingsView(preferences: preferences, calendar: calendar, updater: updater) }
    }

    private var today: [Meeting] {
        calendar.meetings(excluding: preferences.excludedCalendars)
            .filter { $0.isToday && $0.id.start > .now }
    }
}

private struct MenuView: View {
    let today: [Meeting]
    let calendar: CalendarStore
    /// Read by the app, which redraws every minute, so a change in System Settings shows here.
    let opensAtLogin: Bool
    let preferences: Preferences
    let scheduler: AlertScheduler
    let updater: Updater
    @Environment(\.openSettings) private var openSettings

    var body: some View {
        if calendar.hasAccess {
            Section("Today") {
                if today.isEmpty { Text("No more meetings") }
                ForEach(today) { Text("\($0.time)  \($0.title)") }
            }
            if calendar.accounts.isEmpty {
                Section("No calendar account connected") { AddAccountButton() }
            }
        } else {
            CalendarAccessButton(calendar: calendar)
        }
        if !opensAtLogin {
            Section("Won't open after a restart") {
                Button("Turn on Open at login", systemImage: "exclamationmark.triangle") {
                    preferences.opensAtLogin = true
                }
            }
        }
        Section {
            Button("Show a test splash") { scheduler.showTestSplash() }
            Button("Settings…") {
                NSApp.activate()
                openSettings()
            }
            .keyboardShortcut(",")
            Button("Check for Updates…") { updater.check() }
        }
        Section {
            Button("Quit") { NSApp.terminate(nil) }
                .keyboardShortcut("q")
        }
    }
}

private extension Meeting {
    var isToday: Bool { Calendar.current.isDateInToday(id.start) }
    var time: String { id.start.formatted(date: .omitted, time: .shortened) }
}
