using ascending_dispersion_game.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ascending_dispersion_game.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<NewsPost> NewsPosts => Set<NewsPost>();

    public DbSet<GameSession> GameSessions => Set<GameSession>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            // Identity проверяет уникальность email только в коде; закрепляем её в БД, включая скрытые аккаунты.
            user.HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
            user.Property(u => u.BanReason).HasMaxLength(ApplicationUser.BanReasonMaxLength);
        });

        builder.Entity<NewsPost>(post =>
        {
            post.Property(p => p.Title).HasMaxLength(NewsPost.TitleMaxLength);
            post.Property(p => p.Body).HasMaxLength(NewsPost.BodyMaxLength);
            post.HasIndex(p => p.PublishedAt);
            post.HasOne(p => p.Author).WithMany().HasForeignKey(p => p.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<GameSession>(session =>
        {
            session.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
            // Одна активная игра на аккаунт — гарантия БД, а не только проверка в сервисе.
            session.HasIndex(s => s.UserId).IsUnique().HasFilter("\"FinishedAt\" IS NULL");
            session.HasIndex(s => new { s.Level, s.Score });
        });
    }
}
