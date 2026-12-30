import EventKit
import Observation

struct CalendarInfo: Identifiable, Equatable, Sendable {
    let id: String
    let title: String
}

/// The only file that imports EventKit. Keeps itself up to date.
@MainActor @Observable final class CalendarStore {
    private(set) var hasAccess = false
    private(set) var calendars: [CalendarInfo] = []

    func requestAccess() async { fatalError("not implemented") }
    /// Upcoming timed meetings that are neither cancelled nor declined.
    func meetings(excluding calendarIDs: Set<String>) -> [Meeting] { fatalError("not implemented") }
}
