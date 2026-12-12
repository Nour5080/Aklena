using Aklena.Domain.Common;
using Aklena.Domain.Content;

namespace Aklena.Domain.Tests.Content;

public class PreparationMethodTests
{
    private static readonly DateTime Now = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid DishId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private const string ValidSteps = "Fry the onions, then add the rice and water.";

    [Fact]
    public void Submit_TrimsAndIsPending()
    {
        var method = PreparationMethod.Submit(DishId, UserId, "  My way  ", "  " + ValidSteps + "  ", Now);

        Assert.Equal("My way", method.Title);
        Assert.Equal(ValidSteps, method.Instructions);
        Assert.Equal(MethodStatus.PendingReview, method.Status);
        Assert.Equal(DishId, method.DishId);
        Assert.Equal(UserId, method.UserId);
        Assert.Equal(Now, method.CreatedAtUtc);
        Assert.Null(method.ReviewedAtUtc);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("   ab   ")]
    public void Submit_TitleTooShort_Throws(string title)
    {
        var error = Assert.Throws<DomainException>(() =>
            PreparationMethod.Submit(DishId, UserId, title, ValidSteps, Now));

        Assert.Equal("The title must be 3 to 100 characters.", error.Message);
    }

    [Fact]
    public void Submit_TitleTooLong_Throws()
    {
        var title = new string('t', 101);

        var error = Assert.Throws<DomainException>(() =>
            PreparationMethod.Submit(DishId, UserId, title, ValidSteps, Now));

        Assert.Equal("The title must be 3 to 100 characters.", error.Message);
    }

    [Fact]
    public void Submit_StepsTooShort_Throws()
    {
        // 19 letters once the spaces are trimmed.
        var steps = "   " + new string('s', 19) + "   ";

        var error = Assert.Throws<DomainException>(() =>
            PreparationMethod.Submit(DishId, UserId, "Good title", steps, Now));

        Assert.Equal("The steps must be 20 to 4000 characters.", error.Message);
    }

    [Fact]
    public void Submit_StepsTooLong_Throws()
    {
        var steps = new string('s', 4001);

        var error = Assert.Throws<DomainException>(() =>
            PreparationMethod.Submit(DishId, UserId, "Good title", steps, Now));

        Assert.Equal("The steps must be 20 to 4000 characters.", error.Message);
    }

    [Fact]
    public void Publish_SetsStatusAndReviewTime()
    {
        var method = PreparationMethod.Submit(DishId, UserId, "My way", ValidSteps, Now);
        var reviewed = Now.AddHours(2);

        method.Publish(reviewed);

        Assert.Equal(MethodStatus.Published, method.Status);
        Assert.Equal(reviewed, method.ReviewedAtUtc);
    }

    [Fact]
    public void Reject_HidesPublished()
    {
        var method = PreparationMethod.Submit(DishId, UserId, "My way", ValidSteps, Now);
        method.Publish(Now.AddHours(1));
        var reviewed = Now.AddHours(3);

        method.Reject(reviewed);

        Assert.Equal(MethodStatus.Rejected, method.Status);
        Assert.Equal(reviewed, method.ReviewedAtUtc);
    }
}
