import Foundation

struct Meeting: Identifiable, Equatable, Sendable {
    /// Moving an event changes its start, so the moved event counts as a new meeting.
    struct ID: Hashable, Sendable {
        let event: String
        let start: Date
    }

    let id: ID
    let title: String
    let link: URL?

    /// The first Meet, Zoom or Teams link in an event's url, location and notes.
    static func link(in text: String) -> URL? { fatalError("not implemented") }
}
