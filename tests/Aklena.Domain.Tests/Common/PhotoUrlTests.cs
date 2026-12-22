using Aklena.Domain.Common;

namespace Aklena.Domain.Tests.Common;

public class PhotoUrlTests
{
    [Theory]
    [InlineData("https://www.themealdb.com/images/media/meals/a.jpg")]
    [InlineData("https://upload.wikimedia.org/wikipedia/commons/a/ab/A.jpg")]
    [InlineData("https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ab/A.jpg/960px-A.jpg")]
    [InlineData("https://live.staticflickr.com/1/2_3_b.jpg")]
    [InlineData("https://WWW.TheMealDB.com/images/media/meals/a.jpg")]
    public void PhotoUrl_AcceptsTheKnownHosts(string url)
    {
        Assert.True(PhotoUrl.IsValid(url));
    }

    [Theory]
    [InlineData("https://evil.com/a.jpg")]
    [InlineData("http://www.themealdb.com/a.jpg")]
    [InlineData("https://www.themealdb.com.evil.com/a.jpg")]
    [InlineData("https://evil-themealdb.com/a.jpg")]
    [InlineData("https://www.themealdb.com@evil.com/a.jpg")]
    [InlineData(@"https://evil.com\@www.themealdb.com/a.jpg")] // a browser reads "\" as "/", so this goes to evil.com
    [InlineData("https://evil.com/www.themealdb.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    [InlineData(null)]
    public void PhotoUrl_Rejects(string? url)
    {
        Assert.False(PhotoUrl.IsValid(url));
    }
}
