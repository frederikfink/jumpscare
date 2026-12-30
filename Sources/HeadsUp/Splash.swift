import Foundation

/// Meetings with the same start, shown together.
struct Splash: Equatable, Sendable {
    let start: Date
    let meetings: [Meeting]

    /// What belongs on screen at `now`, or nil. Every timing rule lives here.
    static func due(
        _ meetings: [Meeting],
        leadMinutes: Int,
        hiddenUntil: [Meeting.ID: Date],
        now: Date
    ) -> Splash? { fatalError("not implemented") }
}
