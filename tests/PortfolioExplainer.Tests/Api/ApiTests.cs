using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PortfolioExplainer.Application.Clients;
using PortfolioExplainer.Application.Templates;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Tests.Support;

namespace PortfolioExplainer.Tests.Api;

public sealed class ApiTests : IDisposable
{
    private readonly ApiFactory api = new();

    private HttpClient Client => api.Client;

    public void Dispose() => api.Dispose();

    [Fact]
    public async Task Says_where_the_prices_come_from() =>
        Assert.Equal("""{"origin":"Sample"}""", await Client.GetStringAsync("/api/prices"));

    [Fact]
    public async Task Every_listed_client_and_month_has_a_report_and_an_explanation()
    {
        var clients = await GetClients();
        var months = await Client.GetFromJsonAsync<Month[]>("/api/months");
        Assert.Equal(12, clients.Length);
        Assert.Equal(60, months!.Length);
        Assert.All(months, m => Assert.Equal(m.End, m.Start.AddDays(1).AddMonths(1).AddDays(-1)));

        foreach (var (id, month) in clients.SelectMany(c => new[] { months[0], months[30], months[^1] }.Select(m => (c.Id, m))))
        {
            var report = await Client.GetFromJsonAsync<JsonElement>($"/api/clients/{id}/attribution?month={month.Id}");
            var explanation = await Client.GetFromJsonAsync<JsonElement>($"/api/clients/{id}/explanation?month={month.Id}");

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
    [InlineData("/api/clients/nobody/history")]
    [InlineData("/api/overview?month=nonsense")]
    [InlineData("/api/instruments?month=nonsense")]
    [InlineData("/api/templates/nothing/draft?month={latest}")]
    public async Task Unknown_things_are_not_found(string url)
    {
        var latest = (await Client.GetFromJsonAsync<Month[]>("/api/months"))![^1].Id;

        var response = await Client.GetAsync(url.Replace("{latest}", latest));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString()!);
    }

    [Fact]
    public async Task A_client_can_be_added_changed_and_deleted()
    {
        var response = await Client.PostAsJsonAsync("/api/clients", Input("  New Client ", ("ASML", 10m), ("BTC", 0.125m)));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var url = response.Headers.Location!.ToString();
        var added = await Client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("New Client", added.GetProperty("name").GetString());
        Assert.Equal([("ASML", 10m), ("BTC", 0.125m)], Holdings(added));

        // One holding goes, one changes and moves up, one is new.
        var change = await Client.PutAsJsonAsync(url, Input("Renamed", ("BTC", 0.5m), ("SHELL", 7m)));
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        var changed = await Client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("Renamed", changed.GetProperty("name").GetString());
        Assert.Equal([("BTC", 0.5m), ("SHELL", 7m)], Holdings(changed));

        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.PutAsJsonAsync(url, Input("X", ("ASML", 1m)))).StatusCode);
        Assert.Equal(12, (await GetClients()).Length);
    }

    [Fact]
    public async Task Changes_survive_a_restart_and_deleted_sample_clients_stay_deleted()
    {
        await Client.DeleteAsync("/api/clients/bakker");
        await Client.PostAsJsonAsync("/api/clients", Input("New Client", ("ASML", 1m)));

        using var restarted = api.Start();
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
            var response = await Client.SendAsync(request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
        }

        Assert.Equal(12, (await GetClients()).Length);
    }

    [Fact]
    public async Task Every_template_gives_a_draft_that_can_be_saved()
    {
        var month = (await Client.GetFromJsonAsync<Month[]>("/api/months"))![0].Id;
        var templates = await Client.GetFromJsonAsync<TemplateInfo[]>("/api/templates");
        Assert.NotEmpty(templates!);

        foreach (var id in templates!.Select(t => t.Id).Append("random"))
        {
            var draft = await Client.GetFromJsonAsync<JsonElement>($"/api/templates/{id}/draft?month={month}");
            Assert.Equal(HttpStatusCode.Created, (await Client.PostAsJsonAsync("/api/clients", draft)).StatusCode);
        }
    }

    private async Task<ClientSummary[]> GetClients() => (await Client.GetFromJsonAsync<ClientSummary[]>("/api/clients"))!;

    private static ClientInput Input(string name, params (string Id, decimal Quantity)[] holdings) =>
        new(name, holdings.Select(h => new HoldingInput(h.Id, h.Quantity)).ToList());

    private static IEnumerable<(string, decimal)> Holdings(JsonElement details) =>
        details.GetProperty("holdings").EnumerateArray()
            .Select(h => (h.GetProperty("instrumentId").GetString()!, h.GetProperty("quantity").GetDecimal()));
}
