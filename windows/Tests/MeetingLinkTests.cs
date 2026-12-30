namespace Jumpscare.Tests;

public class MeetingLinkTests
{
    [Theory]
    [InlineData("https://meet.google.com/abc-defg-hij")]
    [InlineData("https://zoom.us/j/123456789?pwd=a1B2.1")]
    [InlineData("https://acme-inc.zoom.us/my/sam")]
    [InlineData("https://teams.microsoft.com/l/meetup-join/19%3ameeting_x%40thread.v2/0?context=%7b%22Tid%22%7d")]
    [InlineData("https://teams.microsoft.com/meet/123456?p=xyz")]
    [InlineData("https://teams.live.com/meet/9876?p=abc")]
    public void FindsTheLinkInNotes(string link) =>
        Assert.Equal(link, Meeting.FindLink($"Agenda: https://docs.google.com/x\nJoin: <{link}>.\nBye")?.OriginalString);

    [Fact]
    public void DropsPunctuationAfterTheLink() =>
        Assert.Equal("https://acme.zoom.us/j/123", Meeting.FindLink("Join (https://acme.zoom.us/j/123).")?.OriginalString);

    [Fact]
    public void DecodesLinksInHtmlNotes() =>
        Assert.Equal(
            "https://zoom.us/j/1?a=b&pwd=c",
            Meeting.FindLink("""<a href="https://zoom.us/j/1?a=b&amp;pwd=c">Join</a>""")?.OriginalString);

    [Theory]
    [InlineData("")]
    [InlineData("Meeting room 4")]
    [InlineData("https://meet.google.com.evil.example/abc-defg-hij")]
    [InlineData("https://notzoom.us/j/123")]
    [InlineData("https://zoom.us/pricing")]
    [InlineData("https://support.google.com/meet")]
    public void IgnoresEverythingElse(string text) => Assert.Null(Meeting.FindLink(text));
}
