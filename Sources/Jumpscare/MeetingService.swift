import AppKit

/// What a meeting link opens. Meeting.link(in:) only finds these three.
enum MeetingService: String {
    case meet = "Meet", zoom = "Zoom", teams = "Teams"

    init(_ link: URL) {
        let host = link.host() ?? ""
        if host.hasSuffix("google.com") {
            self = .meet
        } else if host.hasSuffix("zoom.us") {
            self = .zoom
        } else {
            self = .teams
        }
    }

    /// The link that opens a meeting in the Zoom or Teams app, skipping the web page.
    /// nil for the kinds of link those apps don't take, such as Zoom's personal rooms.
    static func appLink(for link: URL) -> URL? {
        guard var parts = URLComponents(url: link, resolvingAgainstBaseURL: false) else { return nil }
        switch MeetingService(link) {
        case .meet:
            return nil
        case .zoom:
            guard let id = parts.path.wholeMatch(of: /\/j\/(\d+)\/?/)?.1 else { return nil }
            parts.scheme = "zoommtg"
            parts.path = "/join"
            let query = parts.percentEncodedQuery.map { "&\($0)" } ?? ""
            parts.percentEncodedQuery = "confno=\(id)\(query)"
        case .teams:
            guard parts.path.hasPrefix("/l/meetup-join/") else { return nil }
            parts.scheme = "msteams"
            parts.host = nil
        }
        parts.fragment = nil
        return parts.url
    }

    /// Opens the app if it's installed, otherwise the link in the browser.
    static func open(_ link: URL) {
        if let appLink = appLink(for: link), app(for: appLink) != nil, NSWorkspace.shared.open(appLink) { return }
        NSWorkspace.shared.open(link)
    }

    /// Google allows its icon on a button like this. Microsoft doesn't, so Teams and Zoom
    /// show the icon of the app on this Mac, and nothing when it isn't installed.
    static func icon(for link: URL) -> NSImage? {
        if MeetingService(link) == .meet { return NSImage(named: "meet") }
        return appLink(for: link).flatMap(app(for:))
            .map { NSWorkspace.shared.icon(forFile: $0.path(percentEncoded: false)) }
    }

    private static func app(for appLink: URL) -> URL? {
        NSWorkspace.shared.urlForApplication(toOpen: appLink)
    }
}
