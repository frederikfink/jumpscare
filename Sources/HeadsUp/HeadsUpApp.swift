import SwiftUI

@main struct HeadsUpApp: App {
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
        MenuBarExtra("Heads Up", systemImage: "calendar") {
            ForEach(calendar.meetings(excluding: preferences.excludedCalendars)) { Text($0.title) }
            Button("Show a test splash") { scheduler.showTestSplash() }
            SettingsLink()
        }
        Settings { Stepper("Minutes before", value: $preferences.leadMinutes, in: 1...60) }
    }
}
