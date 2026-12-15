using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Application.Content.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Aklena.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Content;

/// <summary>User preparation methods with admin review (FR-14, D-52). Unreviewed content is never shown to others.</summary>
public class PreparationMethodService(IAppDbContext db, IUserDirectory users, TimeProvider time)
{
    public async Task<List<PreparationMethodDto>> ListForDishAsync(Guid dishId, Guid? userId, CancellationToken ct)
    {
        await EnsurePublishedDishAsync(dishId, ct);

        var methods = await db.PreparationMethods.AsNoTracking()
            .Where(m => m.DishId == dishId && (m.Status == MethodStatus.Published || (userId != null && m.UserId == userId)))
            .ToListAsync(ct);

        // Few rows per dish, so the two-part order is done in memory: my pending/rejected first, then published.
        var ordered = methods.Where(m => m.Status != MethodStatus.Published).OrderByDescending(m => m.CreatedAtUtc)
            .Concat(methods.Where(m => m.Status == MethodStatus.Published).OrderBy(m => m.CreatedAtUtc).ThenBy(m => m.Id))
            .ToList();

        var names = await users.DisplayNamesAsync(ordered.Select(m => m.UserId).Distinct().ToList(), ct);
        return ordered.Select(m => ToDto(m, names.GetValueOrDefault(m.UserId, "?"), userId)).ToList();
    }

    public async Task<PreparationMethodDto> SubmitAsync(
        Guid dishId, Guid userId, SubmitMethodRequest request, CancellationToken ct)
    {
        await EnsurePublishedDishAsync(dishId, ct);

        await using var transaction = await db.BeginForUserAsync(userId, ct);

        // Limit across all dishes, so one user cannot flood the review queue.
        var pending = await db.PreparationMethods
            .CountAsync(m => m.UserId == userId && m.Status == MethodStatus.PendingReview, ct);
        if (pending >= PreparationMethod.MaxPendingPerUser)
            throw new DomainException($"You already have {PreparationMethod.MaxPendingPerUser} methods waiting for review.");

        var method = PreparationMethod.Submit(
            dishId, userId, request.Title, request.Instructions, time.GetUtcNow().UtcDateTime);
        db.PreparationMethods.Add(method);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var names = await users.DisplayNamesAsync([userId], ct);
        return ToDto(method, names.GetValueOrDefault(userId, "?"), userId);
    }

    public async Task DeleteAsync(Guid methodId, Guid userId, CancellationToken ct)
    {
        var deleted = await db.PreparationMethods
            .Where(m => m.Id == methodId && m.UserId == userId)
            .ExecuteDeleteAsync(ct);

        // Same 404 for someone else's method, so ids cannot be probed.
        if (deleted == 0) throw new NotFoundException("Method not found.");
    }

    public async Task<PagedResult<AdminMethodDto>> ListForAdminAsync(
        MethodStatus? status, int page, int pageSize, CancellationToken ct)
    {
        var query = db.PreparationMethods.AsNoTracking()
            .Where(m => status == null || m.Status == status);

        // No Dish navigation, so the name comes from a subquery. The status stays an enum until after paging.
        var paged = await query
            .OrderBy(m => m.CreatedAtUtc).ThenBy(m => m.Id)
            .Select(m => new
            {
                m.Id,
                m.DishId,
                DishNameAr = db.Dishes.Where(d => d.Id == m.DishId).Select(d => d.NameAr ?? d.NameEn).First(),
                m.Title,
                m.Instructions,
                AuthorId = m.UserId,
                m.Status,
                m.CreatedAtUtc,
                m.ReviewedAtUtc
            })
            .ToPagedResultAsync(page, pageSize, ct);

        // Names are only needed for this page, so they are read after paging.
        var names = await users.DisplayNamesAsync(paged.Items.Select(i => i.AuthorId).Distinct().ToList(), ct);
        var items = paged.Items.Select(i => new AdminMethodDto(
            i.Id, i.DishId, i.DishNameAr, i.Title, i.Instructions, i.AuthorId,
            names.GetValueOrDefault(i.AuthorId, "?"), i.Status.ToString(), i.CreatedAtUtc, i.ReviewedAtUtc)).ToList();

        return new PagedResult<AdminMethodDto>(items, paged.Page, paged.PageSize, paged.TotalCount);
    }

    public async Task PublishAsync(Guid methodId, CancellationToken ct)
    {
        var method = await FindAsync(methodId, ct);
        method.Publish(time.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
    }

    public async Task RejectAsync(Guid methodId, CancellationToken ct)
    {
        var method = await FindAsync(methodId, ct);
        method.Reject(time.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
    }

    private async Task<PreparationMethod> FindAsync(Guid methodId, CancellationToken ct) =>
        await db.PreparationMethods.FirstOrDefaultAsync(m => m.Id == methodId, ct)
        ?? throw new NotFoundException("Method not found.");

    // A pending or rejected dish looks the same as a missing one.
    private async Task EnsurePublishedDishAsync(Guid dishId, CancellationToken ct)
    {
        if (!await db.Dishes.AnyAsync(d => d.Id == dishId && d.Status == DishStatus.Published, ct))
            throw new NotFoundException("Dish not found.");
    }

    private static PreparationMethodDto ToDto(PreparationMethod m, string authorName, Guid? userId) => new(
        m.Id, m.Title, m.Instructions, authorName, m.Status.ToString(), m.UserId == userId, m.CreatedAtUtc);
}
