using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PortfolioExplainer.Api;

namespace PortfolioExplainer.Tests;

public sealed class ApiTests : IDisposable
{
    private readonly string database = Path.Combine(Path.GetTempPath(), $"portfolio-test-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;

    public ApiTests()
    {
        factory = Start();
        client = factory.CreateClient();
    }

    public void Dispose()
    {
        factory.Dispose();
        File.Delete(database);
    }

    [Fact]
    public async Task Says_where_the_prices_come_from() =>
        Assert.Equal("""{"origin":"Sample"}""", await client.GetStringAsync("/api/prices"));

    [Fact]
    public async Task Every_listed_client_and_month_has_a_report_and_an_explanation()
    {
        var clients = await GetClients();
        var months = await client.GetFromJsonAsync<Month[]>("/api/months");
        Assert.Equal(12, clients.Length);
        Assert.Equal(60, months!.Length);
        Assert.All(months, m => Assert.Equal(m.End, m.Start.AddDays(1).AddMonths(1).AddDays(-1)));

        foreach (var (id, month) in clients.SelectMany(c => new[] { months[0], months[30], months[^1] }.Select(m => (c.Id, m))))
        {
            var report = await client.GetFromJsonAsync<JsonElement>($"/api/clients/{id}/attribution?month={month.Id}");
            var explanation = await client.GetFromJsonAsync<JsonElement>($"/api/clients/{id}/explanation?month={month.Id}");

            Assert.StartsWith(month.Id, report.GetProperty("endDate").GetString());
            Assert.Equal(JsonValueKind.String, report.GetProperty("contributions")[0].GetProperty("assetClass").ValueKind);
            Assert.NotEmpty(explanation.GetProperty("text").GetString()!);
        }
    }

    [Theory]
    [InlineData("/api/clients/nobody")]
    [InlineData("/api/clients/nobody/attribution?month={latest}")]
    [InlineData("/api/clients/de-vries/attribution?month=1999-01")]
    [InlineData("/api/clients/de-vries/explanation?month=nonsense")]
    [InlineData("/api/instruments?month=nonsense")]
    [InlineData("/api/templates/nothing/draft?month={latest}")]
    public async Task Unknown_things_are_not_found(string url)
    {
        var latest = (await client.GetFromJsonAsync<Month[]>("/api/months"))![^1].Id;

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url.Replace("{latest}", latest))).StatusCode);
    }

    [Fact]
    public async Task A_client_can_be_added_changed_and_deleted()
    {
        var response = await client.PostAsJsonAsync("/api/clients", Input("  New Client ", ("ASML", 10m), ("BTC", 0.125m)));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var url = response.Headers.Location!.ToString();
        var added = await client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("New Client", added.GetProperty("name").GetString());
        Assert.Equal([("ASML", 10m), ("BTC", 0.125m)], Holdings(added));

        // One holding goes, one changes and moves up, one is new.
        var change = await client.PutAsJsonAsync(url, Input("Renamed", ("BTC", 0.5m), ("SHELL", 7m)));
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        var changed = await client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("Renamed", changed.GetProperty("name").GetString());
        Assert.Equal([("BTC", 0.5m), ("SHELL", 7m)], Holdings(changed));

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(url, Input("X", ("ASML", 1m)))).StatusCode);
        Assert.Equal(12, (await GetClients()).Length);
    }

    [Fact]
    public async Task Changes_survive_a_restart_and_deleted_sample_clients_stay_deleted()
    {
        await client.DeleteAsync("/api/clients/bakker");
        await client.PostAsJsonAsync("/api/clients", Input("New Client", ("ASML", 1m)));

        using var restarted = Start();
        var names = (await restarted.CreateClient().GetFromJsonAsync<ClientSummary[]>("/api/clients"))!.Select(c => c.Name).ToList();

        Assert.Contains("New Client", names);
        Assert.DoesNotContain("J. Bakker", names);
        Assert.Equal(12, names.Count);
    }

    [Theory]
    [InlineData("""{"name":" ","holdings":[{"instrumentId":"ASML","quantity":1}]}""", "name")]
    [InlineData("""{"holdings":[{"instrumentId":"ASML","quantity":1}]}""", "name")]
    [InlineData("""{"name":"A"}""", "holdings")]
    [InlineData("""{"name":"A","holdings":[]}""", "holdings")]
    [InlineData("""{"name":"A","holdings":[null]}""", "holdings")]
    [InlineData("""{"name":"A","holdings":[{"instrumentId":"NOPE","quantity":1}]}""", "holdings")]
    [InlineData("""{"name":"A","holdings":[{"instrumentId":"ASML","quantity":0}]}""", "holdings")]
    [InlineData("""{"name":"A","holdings":[{"instrumentId":"ASML","quantity":-5}]}""", "holdings")]
    [InlineData("""{"name":"A","holdings":[{"instrumentId":"ASML","quantity":1000000001}]}""", "holdings")]
    [InlineData("""{"name":"A","holdings":[{"instrumentId":"ASML","quantity":1},{"instrumentId":"ASML","quantity":2}]}""", "holdings")]
    public async Task Rejects_invalid_clients(string json, string field)
    {
        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put })
        {
            using var request = new HttpRequestMessage(method, method == HttpMethod.Put ? "/api/clients/bakker" : "/api/clients")
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
        }

        Assert.Equal(12, (await GetClients()).Length);
    }

    [Fact]
    public async Task Every_template_gives_a_draft_that_can_be_saved()
    {
        var month = (await client.GetFromJsonAsync<Month[]>("/api/months"))![0].Id;
        var templates = await client.GetFromJsonAsync<TemplateInfo[]>("/api/templates");
        Assert.NotEmpty(templates!);

        foreach (var id in templates!.Select(t => t.Id).Append("random"))
        {
            var draft = await client.GetFromJsonAsync<JsonElement>($"/api/templates/{id}/draft?month={month}");
            Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/clients", draft)).StatusCode);
        }
    }

    // Sample prices and a database per test keep the tests independent of the network and of each other.
    private WebApplicationFactory<Program> Start() => new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
        .UseSetting("Prices:Provider", "Sample")
        .UseSetting("ConnectionStrings:Portfolios", $"Data Source={database};Pooling=False"));

    private async Task<ClientSummary[]> GetClients() => (await client.GetFromJsonAsync<ClientSummary[]>("/api/clients"))!;

    private static ClientInput Input(string name, params (string Id, decimal Quantity)[] holdings) =>
        new(name, holdings.Select(h => new HoldingInput(h.Id, h.Quantity)).ToList());

    private static IEnumerable<(string, decimal)> Holdings(JsonElement details) =>
        details.GetProperty("holdings").EnumerateArray()
            .Select(h => (h.GetProperty("instrumentId").GetString()!, h.GetProperty("quantity").GetDecimal()));
}
