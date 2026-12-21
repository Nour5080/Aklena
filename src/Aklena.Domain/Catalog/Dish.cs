using Aklena.Domain.Common;

namespace Aklena.Domain.Catalog;

public class Dish
{
    public const int MaxNameLength = 200;
    public const int MaxUrlLength = 2048;

    public Guid Id { get; set; }
    public string? NameAr { get; set; }
    public required string NameEn { get; set; }
    public string? DescriptionAr { get; set; }
    public string? DescriptionEn { get; set; }
    public string? InstructionsAr { get; set; }
    public string? InstructionsEn { get; set; }
    public int CuisineId { get; set; }
    public Cuisine? Cuisine { get; private set; }
    public string? VideoUrl { get; private set; }
    public string? ImageUrl { get; set; }
    public int? PrepMinutes { get; set; }
    public Effort? Effort { get; set; }
    public MealTimes Meals { get; set; }
    public DishStatus Status { get; private set; } = DishStatus.PendingReview;
    public DishSource Source { get; set; }

    /// <summary>The dish id in the external source, or the key of a built-in home dish (D-70); null for dishes the admin typed.</summary>
    public string? ExternalId { get; set; }
    public string SearchText { get; private set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; private set; }

    /// <summary>Ordered by Position.</summary>
    public List<DishIngredient> Ingredients { get; } = [];

    public void Publish(DateTime nowUtc)
    {
        if (Status != DishStatus.PendingReview)
            throw new DomainException("Only a dish pending review can be published.");
        if (string.IsNullOrWhiteSpace(NameAr))
            throw new DomainException("NameAr is required to publish.");

        Status = DishStatus.Published;
        PublishedAtUtc = nowUtc;
    }

    /// <summary>Hides the dish from users, whether it was pending or already published.</summary>
    public void Reject()
    {
        Status = DishStatus.Rejected;
        PublishedAtUtc = null;
    }

    /// <summary>Undoes a mistaken reject (D-33).</summary>
    public void ReturnToReview()
    {
        if (Status != DishStatus.Rejected)
            throw new DomainException("Only a rejected dish can return to review.");

        Status = DishStatus.PendingReview;
    }

    /// <summary>Sets the video link; null removes it.</summary>
    public void SetVideoUrl(string? url)
    {
        // "Common." is needed: plain VideoUrl here means the property above.
        if (url is not null && !Common.VideoUrl.IsValid(url))
            throw new DomainException("Video URL must be an https YouTube link.");

        VideoUrl = url;
    }

    /// <summary>Call after changing NameAr or NameEn, so search finds the new names.</summary>
    public void RefreshSearchText() =>
        SearchText = $"{ArabicNormalizer.Normalize(NameAr)} {ArabicNormalizer.Normalize(NameEn)}".Trim();
}
