import AppKit

/// Asks once a second what is due and presents it. Owns snoozes and dismissals.
@MainActor final class AlertScheduler {
    private let calendar: CalendarStore
    private let preferences: Preferences
    private var hiddenUntil: [Meeting.ID: Date] = [:]
    private var testMeeting: Meeting?
    private lazy var presenter = SplashPresenter { [weak self] in self?.handle($0, on: $1) }
    /// Without this, macOS slows down the timers of an app that has no windows open.
    private let activity = ProcessInfo.processInfo.beginActivity(
        options: .userInitiatedAllowingIdleSystemSleep, reason: "Watching for the next meeting")

    init(calendar: CalendarStore, preferences: Preferences) {
        self.calendar = calendar
        self.preferences = preferences
        Task { await calendar.requestAccess() }
        Task {
            while true {
                presentWhatIsDue()
                try? await Task.sleep(for: .seconds(1))
            }
        }
    }

    func showTestSplash() {
        let start = Date.now + TimeInterval(preferences.leadMinutes * 60)
        testMeeting = Meeting(
            id: .init(event: "test", start: start),
            title: "Test meeting",
            link: URL(string: "https://meet.google.com/")
        )
        presentWhatIsDue()
    }

    private func presentWhatIsDue() {
        var meetings = calendar.meetings(excluding: preferences.excludedCalendars)
        if let testMeeting { meetings.append(testMeeting) }
        presenter.present(
            Splash.due(
                meetings, leadMinutes: preferences.leadMinutes, hiddenUntil: hiddenUntil, now: .now))
    }

    private func handle(_ action: SplashAction, on splash: Splash) {
        if case .join(let link) = action { NSWorkspace.shared.open(link) }
        let hidden: Date = if case .snooze = action { .now + 60 } else { .distantFuture }
        for meeting in splash.meetings { hiddenUntil[meeting.id] = hidden }
        presentWhatIsDue()
    }
}
