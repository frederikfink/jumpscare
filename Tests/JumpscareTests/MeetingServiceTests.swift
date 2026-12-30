import Foundation
import Testing
@testable import Jumpscare

@Suite struct MeetingServiceTests {
    @Test(arguments: [
        ("https://zoom.us/j/123456789", "zoommtg://zoom.us/join?confno=123456789"),
        ("https://acme.zoom.us/j/123456789?pwd=a1%2BB2.1", "zoommtg://acme.zoom.us/join?confno=123456789&pwd=a1%2BB2.1"),
        ("https://acme.zoom.us/j/123456789?pwd=x#success", "zoommtg://acme.zoom.us/join?confno=123456789&pwd=x"),
        (
            "https://teams.microsoft.com/l/meetup-join/19%3ameeting_x%40thread.v2/0?context=%7b%22Tid%22%3a%22y%22%7d",
            "msteams:/l/meetup-join/19%3ameeting_x%40thread.v2/0?context=%7b%22Tid%22%3a%22y%22%7d"
        ),
    ]) func opensMeetingsInTheirApp(link: String, appLink: String) {
        #expect(MeetingService.appLink(for: URL(string: link)!)?.absoluteString == appLink)
    }

    @Test(arguments: [
        "https://meet.google.com/abc-defg-hij",
        "https://acme.zoom.us/my/sam",
        "https://zoom.us/w/123456789?tk=x",
        "https://teams.microsoft.com/meet/123456?p=xyz",
        "https://teams.live.com/meet/9876?p=abc",
    ]) func leavesOtherLinksToTheBrowser(link: String) {
        #expect(MeetingService.appLink(for: URL(string: link)!) == nil)
    }

    @Test(arguments: [
        ("https://meet.google.com/abc-defg-hij", MeetingService.meet),
        ("https://acme.zoom.us/j/1", .zoom),
        ("https://teams.live.com/meet/1", .teams),
    ]) func namesTheService(link: String, service: MeetingService) {
        #expect(MeetingService(URL(string: link)!) == service)
    }
}
