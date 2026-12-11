using Aklena.Domain.Catalog;
using Aklena.Domain.Common;

namespace Aklena.Domain.Tests.Catalog;

public class DishTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    private static Dish PendingDish(string? nameAr = "كشري") => new() { NameAr = nameAr, NameEn = "Koshari" };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Publish_WithoutNameAr_Throws(string? nameAr)
    {
        var dish = PendingDish(nameAr);

        var error = Assert.Throws<DomainException>(() => dish.Publish(Now));

        Assert.Equal("NameAr is required to publish.", error.Message);
        Assert.Equal(DishStatus.PendingReview, dish.Status);
        Assert.Null(dish.PublishedAtUtc);
    }

    [Fact]
    public void Publish_FromPending_SetsStatusAndDate()
    {
        var dish = PendingDish();

        dish.Publish(Now);

        Assert.Equal(DishStatus.Published, dish.Status);
        Assert.Equal(Now, dish.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WhenAlreadyPublished_Throws()
    {
        var dish = PendingDish();
        dish.Publish(Now);

        Assert.Throws<DomainException>(() => dish.Publish(Now.AddDays(1)));

        Assert.Equal(Now, dish.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WhenRejected_Throws()
    {
        var dish = PendingDish();
        dish.Reject();

        Assert.Throws<DomainException>(() => dish.Publish(Now));

        Assert.Equal(DishStatus.Rejected, dish.Status);
    }

    [Fact]
    public void Reject_FromPublished_ClearsPublishDate()
    {
        var dish = PendingDish();
        dish.Publish(Now);

        dish.Reject();

        Assert.Equal(DishStatus.Rejected, dish.Status);
        Assert.Null(dish.PublishedAtUtc);
    }

    [Fact]
    public void ReturnToReview_FromRejected_AllowsPublishingAgain()
    {
        var dish = PendingDish();
        dish.Reject();

        dish.ReturnToReview();
        dish.Publish(Now);

        Assert.Equal(DishStatus.Published, dish.Status);
    }

    [Fact]
    public void ReturnToReview_WhenPublished_Throws()
    {
        var dish = PendingDish();
        dish.Publish(Now);

        Assert.Throws<DomainException>(dish.ReturnToReview);

        Assert.Equal(DishStatus.Published, dish.Status);
    }

    [Fact]
    public void SetVideoUrl_Invalid_ThrowsAndKeepsOldUrl()
    {
        var dish = PendingDish();
        dish.SetVideoUrl("https://youtu.be/abc");

        Assert.Throws<DomainException>(() => dish.SetVideoUrl("https://evil.com"));

        Assert.Equal("https://youtu.be/abc", dish.VideoUrl);
    }

    [Fact]
    public void SetVideoUrl_Null_ClearsUrl()
    {
        var dish = PendingDish();
        dish.SetVideoUrl("https://youtu.be/abc");

        dish.SetVideoUrl(null);

        Assert.Null(dish.VideoUrl);
    }

    [Theory]
    [InlineData("مكرونة", "Pasta", "مكرونه pasta")]
    [InlineData(null, "Pasta", "pasta")]
    public void RefreshSearchText_CombinesNormalizedNames(string? nameAr, string nameEn, string expected)
    {
        var dish = new Dish { NameAr = nameAr, NameEn = nameEn };

        dish.RefreshSearchText();

        Assert.Equal(expected, dish.SearchText);
    }
}
