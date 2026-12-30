import Foundation
import Testing
@testable import Jumpscare

private let ten = Date(timeIntervalSince1970: 1_800_000_000)

private func meeting(_ title: String, at start: Date = ten) -> Meeting {
    Meeting(id: .init(event: title, start: start), title: title, link: nil)
}

private func titles(
    _ meetings: [Meeting],
    lead: Int = 1,
    hiddenUntil: [Meeting.ID: Date] = [:],
    at offset: TimeInterval
) -> [String]? {
    Splash.due(meetings, leadMinutes: lead, hiddenUntil: hiddenUntil, now: ten + offset)?
        .meetings.map(\.title)
}

@Suite struct SplashTests {
    @Test(arguments: [1, 3, 5]) func appearsAtTheLeadTime(lead: Int) {
        let leadTime = TimeInterval(-lead * 60)
        #expect(titles([meeting("Planning")], lead: lead, at: leadTime - 1) == nil)
        #expect(titles([meeting("Planning")], lead: lead, at: leadTime) == ["Planning"])
    }

    @Test func staysUpToFiveMinutesIntoTheMeeting() {
        #expect(titles([meeting("Planning")], at: 2 * 60) == ["Planning"])
        #expect(titles([meeting("Planning")], at: 6 * 60) == nil)
    }

    @Test func meetingsStartingTogetherShareASplash() {
        #expect(titles([meeting("Planning"), meeting("Dentist")], at: 0) == ["Dentist", "Planning"])
    }

    @Test func theEarlierMeetingShowsFirst() {
        let early = meeting("Planning")
        let late = meeting("Review", at: ten + 60)
        #expect(titles([late, early], at: 30) == ["Planning"])
        #expect(titles([late, early], hiddenUntil: [early.id: .distantFuture], at: 30) == ["Review"])
    }

    @Test func snoozedMeetingComesBack() {
        let planning = meeting("Planning")
        let snoozed = [planning.id: ten + 60]
        #expect(titles([planning], hiddenUntil: snoozed, at: 59) == nil)
        #expect(titles([planning], hiddenUntil: snoozed, at: 60) == ["Planning"])
    }

    @Test func snoozeNearTheEndStillComesBack() {
        let planning = meeting("Planning")
        #expect(titles([planning], hiddenUntil: [planning.id: ten + 350], at: 351) == ["Planning"])
    }

    @Test func dismissedMeetingStaysAwayUntilItMoves() {
        let dismissed: [Meeting.ID: Date] = [meeting("Planning").id: .distantFuture]
        #expect(titles([meeting("Planning")], hiddenUntil: dismissed, at: 0) == nil)
        #expect(titles([meeting("Planning", at: ten + 600)], hiddenUntil: dismissed, at: 600) == ["Planning"])
    }
}

@Suite struct QuietTests {
    private let planning = meeting("Planning")

    private func isQuiet(hiddenUntil: Date? = nil, at offset: TimeInterval) -> Bool {
        let hidden = hiddenUntil.map { [planning.id: $0] } ?? [:]
        return Splash.isQuiet([planning], leadMinutes: 5, hiddenUntil: hidden, now: ten + offset)
    }

    @Test func neverRestartsAroundAMeeting() {
        #expect(isQuiet(at: -361))
        #expect(!isQuiet(at: -360))
        #expect(!isQuiet(at: 299))
        #expect(isQuiet(at: 300))
    }

    @Test func dismissingDoesNotMakeItQuiet() {
        #expect(!isQuiet(hiddenUntil: .distantFuture, at: 0))
        #expect(isQuiet(hiddenUntil: .distantFuture, at: 300))
    }

    @Test func waitsForASnoozeToEnd() {
        #expect(!isQuiet(hiddenUntil: ten + 350, at: 340))
        #expect(isQuiet(hiddenUntil: ten + 350, at: 650))
    }

    @Test func isQuietWithoutMeetings() {
        #expect(Splash.isQuiet([], leadMinutes: 1, hiddenUntil: [:], now: ten))
    }
}

@Suite struct CountdownTests {
    @Test(arguments: [
        (-300, "in 5:00"), (-58.4, "in 0:59"), (-1, "in 0:01"),
        (0, "now"), (59, "now"), (60, "started 1 min ago"), (150, "started 2 min ago"),
    ] as [(TimeInterval, String)]) func countsDownThenUp(offset: TimeInterval, text: String) {
        #expect(Splash(start: ten, meetings: []).countdown(at: ten + offset) == text)
    }
}
