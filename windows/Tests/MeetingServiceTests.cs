namespace Jumpscare.Tests;

public class MeetingServiceTests
{
    [Theory]
    [InlineData("https://zoom.us/j/123456789", "zoommtg://zoom.us/join?confno=123456789")]
    [InlineData("https://acme.zoom.us/j/123456789?pwd=a1%2BB2.1", "zoommtg://acme.zoom.us/join?confno=123456789&pwd=a1%2BB2.1")]
    [InlineData("https://acme.zoom.us/j/123456789?pwd=x#success", "zoommtg://acme.zoom.us/join?confno=123456789&pwd=x")]
    [InlineData(
        "https://teams.microsoft.com/l/meetup-join/19%3ameeting_x%40thread.v2/0?context=%7b%22Tid%22%3a%22y%22%7d",
        "msteams:/l/meetup-join/19%3ameeting_x%40thread.v2/0?context=%7b%22Tid%22%3a%22y%22%7d")]
    public void OpensMeetingsInTheirApp(string link, string appLink) =>
        Assert.Equal(appLink, MeetingServices.AppLink(new Uri(link)));

    [Theory]
    [InlineData("https://meet.google.com/abc-defg-hij")]
    [InlineData("https://acme.zoom.us/my/sam")]
    [InlineData("https://zoom.us/w/123456789?tk=x")]
    [InlineData("https://teams.microsoft.com/meet/123456?p=xyz")]
    [InlineData("https://teams.live.com/meet/9876?p=abc")]
    public void LeavesOtherLinksToTheBrowser(string link) => Assert.Null(MeetingServices.AppLink(new Uri(link)));

    [Theory]
    [InlineData("https://meet.google.com/abc-defg-hij", MeetingService.Meet)]
    [InlineData("https://acme.zoom.us/j/1", MeetingService.Zoom)]
    [InlineData("https://teams.live.com/meet/1", MeetingService.Teams)]
    public void NamesTheService(string link, MeetingService service) =>
        Assert.Equal(service, MeetingServices.Of(new Uri(link)));
}
