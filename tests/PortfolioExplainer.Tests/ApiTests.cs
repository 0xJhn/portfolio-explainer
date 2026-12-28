using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PortfolioExplainer.Tests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    // Sample prices keep the tests independent of the network.
    private readonly HttpClient client = factory
        .WithWebHostBuilder(host => host.UseSetting("Prices:Provider", "Sample"))
        .CreateClient();

    [Fact]
    public async Task Says_where_the_prices_come_from() =>
        Assert.Equal("""{"origin":"Sample"}""", await client.GetStringAsync("/api/prices"));

    [Fact]
    public async Task Every_listed_client_and_month_has_a_report_and_an_explanation()
    {
        var clients = await client.GetFromJsonAsync<ClientSummary[]>("/api/clients");
        var months = await client.GetFromJsonAsync<string[]>("/api/months");
        Assert.NotEmpty(clients!);
        Assert.Equal(["2026-10", "2026-11"], months!);

        foreach (var id in clients!.Select(c => c.Id))
        {
            foreach (var month in months!)
            {
                var report = await client.GetFromJsonAsync<JsonElement>($"/api/clients/{id}/attribution?month={month}");
                var explanation = await client.GetFromJsonAsync<JsonElement>($"/api/clients/{id}/explanation?month={month}");

                Assert.StartsWith(month, report.GetProperty("endDate").GetString());
                Assert.Equal(JsonValueKind.String, report.GetProperty("contributions")[0].GetProperty("assetClass").ValueKind);
                Assert.NotEmpty(explanation.GetProperty("text").GetString()!);
            }
        }
    }

    [Theory]
    [InlineData("/api/clients/nobody/attribution?month=2026-11")]
    [InlineData("/api/clients/de-vries/attribution?month=2020-01")]
    [InlineData("/api/clients/de-vries/attribution?month=nonsense")]
    [InlineData("/api/clients/de-vries/explanation?month=2026-09")]
    public async Task Unknown_client_or_month_is_not_found(string url) =>
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
}
