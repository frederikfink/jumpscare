import Foundation

/// Meetings with the same start, shown together.
struct Splash: Equatable, Sendable {
    let start: Date
    let meetings: [Meeting]

    /// How long an unanswered splash stays up, counted from the meeting's start or from
    /// the end of a snooze that ran past it.
    private static let grace: TimeInterval = 5 * 60

    /// What belongs on screen at `now`, or nil. Every timing rule lives here.
    static func due(
        _ meetings: [Meeting],
        leadMinutes: Int,
        hiddenUntil: [Meeting.ID: Date],
        now: Date
    ) -> Splash? {
        let due = meetings.filter { meeting in
            let start = meeting.id.start
            let hidden = hiddenUntil[meeting.id] ?? .distantPast
            let appears = max(start - TimeInterval(leadMinutes * 60), hidden)
            return appears <= now && now < max(start, hidden) + grace
        }
        guard let start = due.map(\.id.start).min() else { return nil }
        return Splash(
            start: start,
            meetings: due.filter { $0.id.start == start }.sorted { $0.title < $1.title }
        )
    }
}
