import SwiftUI

@main struct JumpscareApp: App {
    @State private var calendar: CalendarStore
    @State private var preferences: Preferences
    private let scheduler: AlertScheduler

    init() {
        let calendar = CalendarStore()
        let preferences = Preferences()
        _calendar = State(initialValue: calendar)
        _preferences = State(initialValue: preferences)
        scheduler = AlertScheduler(calendar: calendar, preferences: preferences)
    }

    var body: some Scene {
        MenuBarExtra {
            MenuView(today: today, hasAccess: calendar.hasAccess, scheduler: scheduler)
        } label: {
            Image(systemName: "calendar")
            if let next = today.first { Text(next.time) }
        }
        Settings { SettingsView(preferences: preferences, calendar: calendar) }
    }

    private var today: [Meeting] {
        calendar.meetings(excluding: preferences.excludedCalendars)
            .filter { $0.isToday && $0.id.start > .now }
    }
}

private struct MenuView: View {
    let today: [Meeting]
    let hasAccess: Bool
    let scheduler: AlertScheduler
    @Environment(\.openSettings) private var openSettings

    var body: some View {
        if hasAccess {
            Section("Today") {
                if today.isEmpty { Text("No more meetings") }
                ForEach(today) { Text("\($0.time)  \($0.title)") }
            }
        } else {
            CalendarAccessButton()
        }
        Divider()
        Button("Show a test splash") { scheduler.showTestSplash() }
        Button("Settings…") {
            NSApp.activate()
            openSettings()
        }
        .keyboardShortcut(",")
        Divider()
        Button("Quit") { NSApp.terminate(nil) }
            .keyboardShortcut("q")
    }
}

private extension Meeting {
    var isToday: Bool { Calendar.current.isDateInToday(id.start) }
    var time: String { id.start.formatted(date: .omitted, time: .shortened) }
}
