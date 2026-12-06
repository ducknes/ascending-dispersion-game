using ascending_dispersion_game.Data;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Services.News;

public interface INewsService
{
    Task<PagedList<NewsItem>> GetPageAsync(int page);

    Task<NewsPostData?> GetInputAsync(int id);

    Task CreateAsync(NewsPostData input, string authorId);

    Task<bool> UpdateAsync(int id, NewsPostData input);

    Task<bool> DeleteAsync(int id);
}

/// <summary>Лента новостей и её изменение. Методы изменения возвращают <c>false</c> для неизвестного id.</summary>
public class NewsService(ApplicationDbContext db, TimeProvider time) : INewsService
{
    public const int PageSize = 10;

    /// <summary>Новые сверху; Id разводит публикации с одинаковой датой, чтобы страницы не перемешивались.</summary>
    public Task<PagedList<NewsItem>> GetPageAsync(int page) =>
        db.NewsPosts
            .OrderByDescending(p => p.PublishedAt)
            .ThenByDescending(p => p.Id)
            .Select(p => new NewsItem
            {
                Id = p.Id,
                Title = p.Title,
                Body = p.Body,
                PublishedAt = p.PublishedAt,
                AuthorNickname = p.Author.UserName!,
            })
            .ToPageAsync(page, PageSize);

    public async Task<NewsPostData?> GetInputAsync(int id) =>
        await db.NewsPosts
            .Where(p => p.Id == id)
            .Select(p => new NewsPostData(p.Title, p.Body))
            .SingleOrDefaultAsync();

    public async Task CreateAsync(NewsPostData input, string authorId)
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
    public async Task<bool> UpdateAsync(int id, NewsPostData input) =>
        await db.NewsPosts
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Title, input.Title.Trim())
                .SetProperty(p => p.Body, input.Body.Trim())) > 0;

    public async Task<bool> DeleteAsync(int id) =>
        await db.NewsPosts.Where(p => p.Id == id).ExecuteDeleteAsync() > 0;
}
