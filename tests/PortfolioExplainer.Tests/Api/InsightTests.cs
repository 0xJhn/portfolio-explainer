using System.Net.Http.Json;
using System.Text.Json;
using PortfolioExplainer.Tests.Support;

namespace PortfolioExplainer.Tests.Api;

/// <summary>The history, overview and market must tell the same story as the report of a single month.</summary>
public sealed class InsightTests : IDisposable
{
    private readonly ApiFactory api = new();

    public void Dispose() => api.Dispose();

    [Fact]
    public async Task History_matches_the_report_of_every_month()
    {
        var history = (await Get("/api/clients/de-vries/history")).EnumerateArray().ToList();
        Assert.Equal(60, history.Count);

        foreach (var month in new[] { history[0], history[30], history[^1] })
        {
            var report = await Get($"/api/clients/de-vries/attribution?month={month.GetProperty("month").GetString()}");

            Assert.Equal(Math.Round(Number(report, "startValue"), 2), Number(month, "startValue"));
            Assert.Equal(Math.Round(Number(report, "endValue"), 2), Number(month, "endValue"));
            Assert.Equal(Math.Round(Number(report, "returnPercent"), 4), Number(month, "returnPercent"));
        }

        Assert.All(history.Zip(history.Skip(1)), pair =>
            Assert.Equal(Number(pair.First, "endValue"), Number(pair.Second, "startValue")));
    }

    [Fact]
    public async Task Overview_adds_up_and_names_the_biggest_mover()
    {
        var overview = await Get($"/api/overview?month={await LatestMonth()}");
        var clients = overview.GetProperty("clients").EnumerateArray().ToList();

        Assert.Equal(12, clients.Count);
        Assert.Equal(clients.Sum(c => Number(c, "value")), Number(overview, "value"), 0);
        Assert.Equal(clients.Sum(c => Number(c, "change")), Number(overview, "change"), 0);
        Assert.Equal(100m, overview.GetProperty("allocation").EnumerateArray().Sum(a => Number(a, "percent")), 2);

        foreach (var client in clients)
        {
            var report = await Get(
                $"/api/clients/{client.GetProperty("clientId").GetString()}/attribution?month={await LatestMonth()}");
            var points = report.GetProperty("contributions").EnumerateArray().Select(c => Number(c, "contributionPoints"));

            Assert.Equal(Math.Round(points.Max(Math.Abs), 4), Math.Abs(Number(client.GetProperty("mover"), "contributionPoints")));
            Assert.Equal(100m, client.GetProperty("allocation").EnumerateArray().Sum(a => Number(a, "percent")), 2);
            Assert.Equal(12, client.GetProperty("trend").GetArrayLength());
            Assert.Equal(Number(client, "value"), client.GetProperty("trend")[11].GetDecimal());
        }
    }

    [Fact]
    public async Task The_first_month_has_a_short_trend()
    {
        var first = (await Get("/api/months"))[0].GetProperty("id").GetString();
        var overview = await Get($"/api/overview?month={first}");

        Assert.Equal(2, overview.GetProperty("clients")[0].GetProperty("trend").GetArrayLength());
    }

    [Fact]
    public async Task Market_returns_follow_from_its_prices()
    {
        var market = await Get("/api/market");
        Assert.Equal(60, market.GetProperty("months").GetArrayLength());
        Assert.Equal(14, market.GetProperty("instruments").GetArrayLength());

        foreach (var instrument in market.GetProperty("instruments").EnumerateArray())
        {
            var prices = instrument.GetProperty("prices").EnumerateArray().Select(p => p.GetDecimal())
                .Prepend(Number(instrument, "startPrice")).ToList();
            var months = instrument.GetProperty("monthReturns").EnumerateArray().Select(p => p.GetDecimal()).ToList();
            var years = instrument.GetProperty("yearReturns").EnumerateArray().ToList();

            Assert.Equal((prices[60] / prices[59] - 1) * 100, months[59], 1);
            Assert.Equal((prices[60] / prices[48] - 1) * 100, years[59].GetDecimal(), 1);
            Assert.Equal(JsonValueKind.Null, years[10].ValueKind);
            Assert.Equal((prices[12] / prices[0] - 1) * 100, years[11].GetDecimal(), 1);
        }
    }

    private async Task<string> LatestMonth() => (await Get("/api/months")).EnumerateArray().Last().GetProperty("id").GetString()!;

    private async Task<JsonElement> Get(string url) => await api.Client.GetFromJsonAsync<JsonElement>(url);

    private static decimal Number(JsonElement element, string property) => element.GetProperty(property).GetDecimal();
}
