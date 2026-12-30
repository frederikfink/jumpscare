namespace Jumpscare.Tests;

public class UpdateTests
{
    // Made by scripts/windows-update.sh with a throwaway key.
    private const string Key = "ItKMq0+7JjJr+E4zJXIBrjrHRy76ueVX7kwx4KMbo1A=";
    private const string Feed = "B86iUIWByJL1AsQ8mEnhy1c/b2sc0ZJATijXibfPpKSck6bkeq10qtLfmC+vAHXwdDwctPM3VlV6L4fBm9W8CQ==\n{\"version\":\"1.4\",\"url\":\"https://example.com/Jumpscare-Setup.exe\",\"sha256\":\"aa\"}";

    [Fact]
    public void ReadsASignedFeed()
    {
        var update = Update.Parse(Feed, Key);
        Assert.Equal(new Version(1, 4), update?.Version);
        Assert.Equal("https://example.com/Jumpscare-Setup.exe", update?.Url.AbsoluteUri);
        Assert.Equal("aa", update?.Sha256);
    }

    [Fact]
    public void RefusesAnEditedFeed() => Assert.Null(Update.Parse(Feed.Replace("1.4", "9.9"), Key));

    [Fact]
    public void RefusesAnotherKey() => Assert.Null(Update.Parse(Feed, "uH9sSPbQ7WmxDELcnJviuk3Vr7eQSt5TfDdodlorLwc="));

    [Theory]
    [InlineData("")]
    [InlineData("Not Found")]
    [InlineData("AAAA\n{}")]
    [InlineData("<html>\n</html>")]
    public void RefusesAnythingElse(string feed) => Assert.Null(Update.Parse(feed, Key));
}
