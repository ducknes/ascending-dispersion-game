using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace AscendingDispersionGame.Tests;

/// <summary>Один контейнер PostgreSQL на все тесты; каждый сценарий работает в своей базе.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string AdminEmail = "admin@example.test";
    public const string AdminNickname = "admin";
    public const string AdminPassword = "Admin-Pass1";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>
    /// Строка подключения к ещё не созданной базе; её создают миграции при старте приложения.
    /// Без пула: пулы баз уже завершённых тестов держали бы соединения и исчерпали max_connections.
    /// </summary>
    public string NewDatabase() =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = $"test_{Guid.NewGuid():N}",
            Pooling = false,
        }.ConnectionString;

    public WebApplicationFactory<Program> CreateApp(string? connectionString = null, string adminPassword = AdminPassword) =>
        CreateApp(connectionString ?? NewDatabase(), AdminEmail, AdminNickname, adminPassword);

    public static WebApplicationFactory<Program> CreateApp(
        string connectionString, string adminEmail, string adminNickname, string adminPassword) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:DefaultConnection", connectionString)
            // Явные значения перекрывают локальные user-secrets разработчика.
            .UseSetting("Admin:Email", adminEmail)
            .UseSetting("Admin:Nickname", adminNickname)
            .UseSetting("Admin:Password", adminPassword));
}

[CollectionDefinition(Name)]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
