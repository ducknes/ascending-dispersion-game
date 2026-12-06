using System.Net;

namespace AscendingDispersionGame.Tests;

[Collection(PostgresCollection.Name)]
public class HomePageTests(PostgresFixture postgres)
{
    [Fact]
    public async Task HomePage_RendersLayoutWithLocalBootstrap()
    {
        await using var app = postgres.CreateApp();
        var client = app.CreateClient();

        var page = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("Числа по возрастанию", html);
        Assert.Contains("/lib/bootstrap/dist/css/bootstrap.min.css", html);

        var css = await client.GetAsync("/lib/bootstrap/dist/css/bootstrap.min.css");
        Assert.Equal(HttpStatusCode.OK, css.StatusCode);
    }
}
