using ascending_dispersion_game.ViewModels.Statistics;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Services.Common;

public static class PagingExtensions
{
    /// <summary>Номер страницы зажимается в допустимые границы, как в ленте новостей.</summary>
    public static async Task<PagedList<T>> ToPageAsync<T>(this IQueryable<T> ordered, int page, int pageSize)
    {
        var total = await ordered.CountAsync();
        var totalPages = Math.Max(1, (total + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedList<T> { Items = items, Page = page, TotalPages = totalPages };
    }
}
