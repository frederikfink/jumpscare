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
    static func link(in text: String) -> URL? {
        let pattern =
            #"https://("#
            + #"meet\.google\.com/([a-z]{3}-[a-z]{4}-[a-z]{3}|lookup/)"#
            + #"|([a-z0-9-]+\.)*zoom\.us/(j|my|w|s)/"#
            + #"|teams\.microsoft\.com/(l/meetup-join|meet)/"#
            + #"|teams\.live\.com/meet/"#
            + #")[^\s"'<>]*"#
        guard let match = text.range(of: pattern, options: [.regularExpression, .caseInsensitive])
        else { return nil }
        let link = text[match]
            .replacingOccurrences(of: "&amp;", with: "&")
            .trimmingCharacters(in: CharacterSet(charactersIn: ".,;:!?)]"))
        return URL(string: link)
    }
}
