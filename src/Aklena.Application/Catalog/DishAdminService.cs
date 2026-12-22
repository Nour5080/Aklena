using System.Linq.Expressions;
using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

public class DishAdminService(IAppDbContext db, TimeProvider time)
{
    private static readonly Expression<Func<Dish, AdminDishDto>> ToDto = d => new AdminDishDto(
        d.Id,
        d.NameAr,
        d.NameEn,
        d.DescriptionAr,
        d.DescriptionEn,
        d.InstructionsAr,
        d.InstructionsEn,
        d.CuisineId,
        d.Cuisine!.NameAr,
        d.VideoUrl,
        d.ImageUrl,
        d.PrepMinutes,
        d.Effort == null ? null : d.Effort.ToString(),
        MealsText(d.Meals),
        d.Status.ToString(),
        d.Source.ToString(),
        d.CreatedAtUtc,
        d.PublishedAtUtc);

    public Task<PagedResult<AdminDishDto>> ListAsync(
        DishStatus? status, int page, int pageSize, CancellationToken ct) =>
        db.Dishes
            .Where(d => status == null || d.Status == status)
            .OrderByDescending(d => d.CreatedAtUtc).ThenBy(d => d.Id)
            .Select(ToDto)
            .ToPagedResultAsync(page, pageSize, ct);

    public async Task<AdminDishDto> GetAsync(Guid id, CancellationToken ct) =>
        await db.Dishes.Where(d => d.Id == id).Select(ToDto).SingleOrDefaultAsync(ct) ?? throw DishNotFound();

    /// <summary>Adds a dish written by the admin. It needs no review, so it is published at once.</summary>
    public async Task<AdminDishDto> CreateAsync(UpsertDishRequest request, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var dish = new Dish { NameEn = request.NameEn, Source = DishSource.Admin, CreatedAtUtc = now };
        await ApplyAsync(dish, request, ct);
        dish.Publish(now);

        db.Dishes.Add(dish);
        await db.SaveChangesAsync(ct);
        return await GetAsync(dish.Id, ct);
    }

    public async Task UpdateAsync(Guid id, UpsertDishRequest request, CancellationToken ct)
    {
        var dish = await FindAsync(id, ct);
        await ApplyAsync(dish, request, ct);
        await db.SaveChangesAsync(ct);
    }

    public Task PublishAsync(Guid id, CancellationToken ct) =>
        ChangeAsync(id, dish => dish.Publish(time.GetUtcNow().UtcDateTime), ct);

    public Task RejectAsync(Guid id, CancellationToken ct) => ChangeAsync(id, dish => dish.Reject(), ct);

    public Task ReturnToReviewAsync(Guid id, CancellationToken ct) =>
        ChangeAsync(id, dish => dish.ReturnToReview(), ct);

    private async Task ChangeAsync(Guid id, Action<Dish> change, CancellationToken ct)
    {
        change(await FindAsync(id, ct));
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyAsync(Dish dish, UpsertDishRequest request, CancellationToken ct)
    {
        var nameAr = NullIfBlank(request.NameAr);
        if (nameAr is null && dish.Status == DishStatus.Published)
            throw new DomainException("A published dish must keep its Arabic name.");

        var imageUrl = NullIfBlank(request.ImageUrl);
        if (imageUrl is not null && !PhotoUrl.IsValid(imageUrl))
            throw new DomainException("Image URL must be an https link to TheMealDB, Wikimedia or Flickr.");

        if (!await db.Cuisines.AnyAsync(c => c.Id == request.CuisineId, ct))
            throw new DomainException("Unknown cuisine.");

        dish.SetVideoUrl(NullIfBlank(request.VideoUrl));
        dish.NameAr = nameAr;
        dish.NameEn = request.NameEn.Trim();
        dish.DescriptionAr = NullIfBlank(request.DescriptionAr);
        dish.DescriptionEn = NullIfBlank(request.DescriptionEn);
        dish.InstructionsAr = NullIfBlank(request.InstructionsAr);
        dish.InstructionsEn = NullIfBlank(request.InstructionsEn);
        dish.CuisineId = request.CuisineId;
        dish.ImageUrl = imageUrl;
        dish.PrepMinutes = request.PrepMinutes;
        dish.Effort = request.Effort;
        dish.Meals = request.Meals;
    }

    private async Task<Dish> FindAsync(Guid id, CancellationToken ct) =>
        await db.Dishes.SingleOrDefaultAsync(d => d.Id == id, ct) ?? throw DishNotFound();

    private static NotFoundException DishNotFound() => new("Dish not found.");

    // Not ToString() inside the query: SQL would turn a pair of meals into its number.
    private static string MealsText(MealTimes meals) => meals.ToString();

    // Forms send "" for an empty field; store it as "no value".
    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
