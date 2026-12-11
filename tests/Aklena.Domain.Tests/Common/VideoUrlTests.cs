using Aklena.Domain.Common;

namespace Aklena.Domain.Tests.Common;

public class VideoUrlTests
{
    [Theory]
    [InlineData("https://youtube.com/watch?v=abc")]
    [InlineData("https://www.youtube.com/watch?v=abc")]
    [InlineData("https://m.youtube.com/watch?v=abc")]
    [InlineData("https://youtu.be/abc")]
    [InlineData("https://WWW.YouTube.com/watch?v=abc")]
    public void VideoUrl_AcceptsYoutubeHosts(string url)
    {
        Assert.True(VideoUrl.IsValid(url));
    }

    [Theory]
    [InlineData("http://youtube.com/x")]
    [InlineData("https://evil.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://youtube.com.evil.com")]
    [InlineData("https://youtube.com@evil.com/x")]
    [InlineData("https://evil.com/youtube.com")]
    [InlineData("youtube.com/watch?v=abc")]
    [InlineData("")]
    [InlineData(null)]
    public void VideoUrl_Rejects(string? url)
    {
        Assert.False(VideoUrl.IsValid(url));
    }
}
