import Foundation
import Testing
@testable import Jumpscare

@Suite struct MeetingLinkTests {
    @Test(arguments: [
        "https://meet.google.com/abc-defg-hij",
        "https://zoom.us/j/123456789?pwd=a1B2.1",
        "https://acme-inc.zoom.us/my/sam",
        "https://teams.microsoft.com/l/meetup-join/19%3ameeting_x%40thread.v2/0?context=%7b%22Tid%22%7d",
        "https://teams.microsoft.com/meet/123456?p=xyz",
        "https://teams.live.com/meet/9876?p=abc",
    ]) func findsTheLinkInNotes(link: String) {
        #expect(Meeting.link(in: "Agenda: https://docs.google.com/x\nJoin: <\(link)>.\nBye")?.absoluteString == link)
    }

    @Test func dropsPunctuationAfterTheLink() {
        #expect(
            Meeting.link(in: "Join (https://acme.zoom.us/j/123).")?.absoluteString
                == "https://acme.zoom.us/j/123")
    }

    @Test func decodesLinksInHTMLNotes() {
        #expect(
            Meeting.link(in: #"<a href="https://zoom.us/j/1?a=b&amp;pwd=c">Join</a>"#)?.absoluteString
                == "https://zoom.us/j/1?a=b&pwd=c")
    }

    @Test(arguments: [
        "",
        "Meeting room 4",
        "https://meet.google.com.evil.example/abc-defg-hij",
        "https://notzoom.us/j/123",
        "https://zoom.us/pricing",
        "https://support.google.com/meet",
    ]) func ignoresEverythingElse(text: String) {
        #expect(Meeting.link(in: text) == nil)
    }
}
