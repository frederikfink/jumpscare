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
    private var entries: [(calendarID: String, meeting: Meeting)] = []
    @ObservationIgnored private let store = EKEventStore()

    init() {
        Task {
            for await _ in NotificationCenter.default.notifications(named: .EKEventStoreChanged).map({ _ in }) {
                reload()
            }
        }
        // Asking for a sync each minute catches meetings booked at the last moment, and
        // reloading moves the window of upcoming days along.
        Task {
            while true {
                reload()
                store.refreshSourcesIfNecessary()
                try? await Task.sleep(for: .seconds(60))
            }
        }
    }

    func requestAccess() async {
        _ = try? await store.requestFullAccessToEvents()
        reload()
    }

    /// Timed meetings from the past day to the next two that are neither cancelled nor declined.
    func meetings(excluding calendarIDs: Set<String>) -> [Meeting] {
        // The same invitation can sit in two calendars.
        var seen: Set<Meeting.ID> = []
        return entries
            .filter { !calendarIDs.contains($0.calendarID) && seen.insert($0.meeting.id).inserted }
            .map(\.meeting)
    }

    private func reload() {
        hasAccess = EKEventStore.authorizationStatus(for: .event) == .fullAccess
        guard hasAccess else {
            calendars = []
            entries = []
            return
        }
        calendars = store.calendars(for: .event)
            .map { CalendarInfo(id: $0.calendarIdentifier, title: $0.title) }
            .sorted { $0.title.localizedStandardCompare($1.title) == .orderedAscending }

        // Reaches back a day, so a snoozed meeting is still here when its snooze ends.
        let day: TimeInterval = 24 * 60 * 60
        let from = Date.now - day
        let predicate = store.predicateForEvents(
            withStart: from, end: .now + 2 * day, calendars: nil)
        entries = store.events(matching: predicate)
            .filter { $0.isMeeting && $0.startDate >= from }
            .sorted { $0.startDate < $1.startDate }
            .map { ($0.calendar.calendarIdentifier, Meeting($0)) }
    }
}

private extension EKEvent {
    var isMeeting: Bool {
        let isDeclined = (attendees ?? []).contains { $0.isCurrentUser && $0.participantStatus == .declined }
        return !isAllDay && status != .canceled && !isDeclined
    }
}

private extension Meeting {
    init(_ event: EKEvent) {
        self.init(
            id: ID(
                event: event.calendarItemExternalIdentifier ?? event.calendarItemIdentifier,
                start: event.startDate
            ),
            title: event.title ?? "Untitled",
            link: Meeting.link(
                in: [event.url?.absoluteString, event.location, event.notes]
                    .compactMap(\.self).joined(separator: "\n"))
        )
    }
}
