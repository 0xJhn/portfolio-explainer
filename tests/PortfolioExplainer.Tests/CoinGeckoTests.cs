using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using PortfolioExplainer.Api;
using PortfolioExplainer.MarketData;

namespace PortfolioExplainer.Tests;

public class CoinGeckoTests
{
    private static readonly DateOnly October = new(2026, 10, 31);
    private static readonly DateOnly November = new(2026, 11, 30);

    [Fact]
    public async Task Uses_real_prices_for_crypto_and_the_exchange_rate_only()
    {
        var loaded = await Load(new FakeCoinGecko());

        Assert.Equal(PriceOrigin.CoinGecko, loaded.Origin);
        Assert.Equal(80_000m, loaded.Source.GetPrice("BTC", November));
        Assert.Equal(2_000m, loaded.Source.GetPrice("ETH", November));
        Assert.Equal(0.9m, loaded.Source.GetExchangeRate("USD", "EUR", November));
        Assert.Equal(1m, loaded.Source.GetExchangeRate("EUR", "EUR", November));
        Assert.Equal(782m, loaded.Source.GetPrice("ASML", November));
        Assert.Equal(new SamplePriceSource().ValuationDates, loaded.Source.ValuationDates);
    }

    [Fact]
    public async Task Uses_midnight_after_the_valuation_date_as_its_closing_price()
    {
        var loaded = await Load(new FakeCoinGecko());

        // The fake price rises by 1 a day. 31 October closes when 1 November starts.
        Assert.Equal(80_000m - 30, loaded.Source.GetPrice("BTC", October));
    }

    [Fact]
    public async Task Needs_only_three_requests() // Without a key, CoinGecko only accepts a few a minute.
    {
        var api = new FakeCoinGecko();

        await Load(api);

        Assert.Equal(3, api.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "{}")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, """{"prices":[]}""")]
    [InlineData(HttpStatusCode.OK, """{"prices":[[1790812800000,72000],[1793491200000,72000]]}""")]
    [InlineData(HttpStatusCode.OK, """{"prices":[[1790812800000,72000],[1793491200000,72000],[1796083200000,0]]}""")]
    [InlineData(HttpStatusCode.OK, """{"prices":[[1790812800000,72000],[1793491200000,72000],[1796086800000,72000]]}""")]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task Uses_no_real_price_at_all_when_one_is_missing(HttpStatusCode status, string body)
    {
        var loaded = await Load(new FakeCoinGecko { LastResponse = (status, body) });

        Assert.Equal(PriceOrigin.SampleAfterFailure, loaded.Origin);
        Assert.Equal(100_000m, loaded.Source.GetPrice("BTC", October));
        Assert.Equal(90_000m, loaded.Source.GetPrice("BTC", November));
    }

    [Fact]
    public async Task Sends_an_api_key_only_when_there_is_one()
    {
        var without = new FakeCoinGecko();
        var with = new FakeCoinGecko();

        await Load(without);
        await Load(with, apiKey: "test-value");

        Assert.All(without.Keys, Assert.Null);
        Assert.All(with.Keys, key => Assert.Equal("test-value", key));
    }

    [Fact]
    public async Task Sample_prices_need_no_network()
    {
        var api = new FakeCoinGecko();

        var loaded = await Load(api, provider: "Sample");

        Assert.Equal(PriceOrigin.Sample, loaded.Origin);
        Assert.Empty(api.Requests);
    }

    [Fact]
    public async Task Rejects_an_unknown_provider() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => Load(new FakeCoinGecko(), provider: "Typo"));

    private static Task<LoadedPrices> Load(FakeCoinGecko api, string provider = "CoinGecko", string? apiKey = null) =>
        PriceSetup.LoadAsync(new PriceSettings { Provider = provider, ApiKey = apiKey }, NullLogger.Instance, api);

    /// <summary>Answers like CoinGecko, with an optional different answer to the last request.</summary>
    private class FakeCoinGecko : HttpMessageHandler
    {
        private static readonly DateTimeOffset LastDay = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

        public (HttpStatusCode Status, string Body)? LastResponse { get; init; }

        public List<string> Requests { get; } = [];

        public List<string?> Keys { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.PathAndQuery;
            Requests.Add(url);
            Keys.Add(request.Headers.TryGetValues("x-cg-demo-api-key", out var values) ? values.Single() : null);

            var finalPrice = url.Contains("ethereum") ? 2_000 : url.Contains("vs_currency=eur") ? 72_000 : 80_000;
            var days = Enumerable.Range(0, 62)
                .Select(ago => $"[{LastDay.AddDays(-ago).ToUnixTimeMilliseconds()},{finalPrice - ago}]");
            var (status, body) = Requests.Count == 3 && LastResponse is { } last
                ? last
                : (HttpStatusCode.OK, $$"""{"prices":[{{string.Join(",", days)}}]}""");

            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
