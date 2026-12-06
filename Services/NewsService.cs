using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.ViewModels.AdminNews;
using ascending_dispersion_game.ViewModels.News;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Services;

/// <summary>Лента новостей и её изменение. Методы изменения возвращают <c>false</c> для неизвестного id.</summary>
public class NewsService(ApplicationDbContext db, TimeProvider time)
{
    public const int PageSize = 10;

    /// <summary>Новые сверху; Id разводит публикации с одинаковой датой, чтобы страницы не перемешивались.</summary>
    public async Task<NewsPageViewModel> GetPageAsync(int page)
    {
        var total = await db.NewsPosts.CountAsync();
        var totalPages = Math.Max(1, (total + PageSize - 1) / PageSize);
        page = Math.Clamp(page, 1, totalPages);

        var items = await db.NewsPosts
            .OrderByDescending(p => p.PublishedAt)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(p => new NewsItemViewModel
            {
                Id = p.Id,
                Title = p.Title,
                Body = p.Body,
                PublishedAt = p.PublishedAt,
                AuthorNickname = p.Author.UserName!,
            })
            .ToListAsync();

        return new NewsPageViewModel { Items = items, Page = page, TotalPages = totalPages };
    }

    public async Task<NewsPostInputModel?> GetInputAsync(int id) =>
        await db.NewsPosts
            .Where(p => p.Id == id)
            .Select(p => new NewsPostInputModel { Title = p.Title, Body = p.Body })
            .SingleOrDefaultAsync();

    public async Task CreateAsync(NewsPostInputModel input, string authorId)
    {
        db.NewsPosts.Add(new NewsPost
        {
            Title = input.Title.Trim(),
            Body = input.Body.Trim(),
            PublishedAt = time.GetUtcNow(),
            AuthorId = authorId,
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Меняет только текст: автор и дата публикации остаются прежними.</summary>
    public async Task<bool> UpdateAsync(int id, NewsPostInputModel input) =>
        await db.NewsPosts
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Title, input.Title.Trim())
                .SetProperty(p => p.Body, input.Body.Trim())) > 0;

    public async Task<bool> DeleteAsync(int id) =>
        await db.NewsPosts.Where(p => p.Id == id).ExecuteDeleteAsync() > 0;
}
