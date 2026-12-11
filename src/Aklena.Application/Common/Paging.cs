using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Common;

public static class Paging
{
    public const int DefaultPageSize = 20;
    private const int MaxPageSize = 50;
    private const int MaxPage = 1_000_000; // keeps "rows to skip" inside an int

    /// <summary>Returns one page. Out-of-range values are moved to the nearest allowed value.</summary>
    /// <param name="query">Must already be ordered, or pages may repeat or miss rows.</param>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Clamp(page, 1, MaxPage);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<T>(items, page, pageSize, total);
    }
}
