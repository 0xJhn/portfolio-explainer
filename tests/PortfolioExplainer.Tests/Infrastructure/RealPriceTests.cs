using System.Net;
using System.Web;
using Microsoft.Extensions.Logging.Abstractions;
using PortfolioExplainer.Application.Markets;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Infrastructure.MarketData;

namespace PortfolioExplainer.Tests.Infrastructure;

public class RealPriceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly First = new(2021, 11, 30);
    private static readonly DateOnly October = new(2026, 10, 31);
    private static readonly DateOnly November = new(2026, 11, 30);

    [Fact]
    public async Task Uses_real_prices_for_crypto_and_the_exchange_rate_only()
    {
        var loaded = await Load(new FakeServices());
        var sample = await Load(new FakeServices(), provider: "Sample");

        Assert.Equal(PriceOrigin.Real, loaded.Origin);
        Assert.Equal(FakeServices.PriceOn(November), loaded.Source.GetPrice("BTC", November));
        Assert.Equal(FakeServices.PriceOn(First), loaded.Source.GetPrice("ADA", First));
        Assert.Equal(sample.Source.GetPrice("ASML", November), loaded.Source.GetPrice("ASML", November));
        Assert.Equal(1m, loaded.Source.GetExchangeRate("EUR", "EUR", November));
        Assert.Equal(61, loaded.Source.ValuationDates.Count);
        Assert.False(loaded.Source.IsInvented("BTC"));
        Assert.True(loaded.Source.IsInvented("ASML"));
        Assert.False(loaded.Source.IsInvented("CASH-EUR"));
        Assert.True(sample.Source.IsInvented("BTC"));
    }

    [Fact]
    public async Task Uses_the_last_published_exchange_rate_in_a_weekend()
    {
        var loaded = await Load(new FakeServices());

        // 31 October 2026 is a Saturday, so the rate of Friday the 30th counts.
        Assert.Equal(0.30m, loaded.Source.GetExchangeRate("USD", "EUR", October));
    }

    [Theory]
    [InlineData("adausd", HttpStatusCode.TooManyRequests, "{}")]
    [InlineData("adausd", HttpStatusCode.OK, """{"data":{"ohlc":[]}}""")]
    [InlineData("adausd", HttpStatusCode.OK, """{"code":"400.002"}""")]
    [InlineData("adausd", HttpStatusCode.OK, "not json")]
    [InlineData("frankfurter", HttpStatusCode.InternalServerError, "")]
    [InlineData("frankfurter", HttpStatusCode.OK, """{"rates":{"2021-11-30":{"EUR":0.9}}}""")]
    public async Task Uses_no_real_price_at_all_when_one_is_missing(string service, HttpStatusCode status, string body)
    {
        var loaded = await Load(new FakeServices { Broken = (service, status, body) });
        var sample = await Load(new FakeServices(), provider: "Sample");

        Assert.Equal(PriceOrigin.SampleAfterFailure, loaded.Origin);
        Assert.Equal(sample.Source.GetPrice("BTC", November), loaded.Source.GetPrice("BTC", November));
    }

    [Fact]
    public async Task Sample_prices_need_no_network()
    {
        var services = new FakeServices();

        Assert.Equal(PriceOrigin.Sample, (await Load(services, provider: "Sample")).Origin);
        Assert.Equal(0, services.Requests);
    }

    [Fact]
    public async Task Rejects_an_unknown_provider() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => Load(new FakeServices(), provider: "Typo"));

    private static Task<LoadedPrices> Load(FakeServices services, string provider = "Real") =>
        PriceLoader.LoadAsync(new PriceSettings { Provider = provider }, Now, NullLogger.Instance, services);

    /// <summary>Answers like Bitstamp and Frankfurter. Prices differ per day, so a wrong day shows up.</summary>
    private class FakeServices : HttpMessageHandler
    {
        private int requests;

        public (string Service, HttpStatusCode Status, string Body)? Broken { get; init; }

        public int Requests => requests;

        public static decimal PriceOn(DateOnly date) => date.DayNumber / 10m;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref requests);
            var url = request.RequestUri!;
            var (status, body) = Broken is { } broken && url.ToString().Contains(broken.Service)
                ? (broken.Status, broken.Body)
                : (HttpStatusCode.OK, url.Host == "www.bitstamp.net" ? Candles(url) : Rates());

            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }

        private static string Candles(Uri url)
        {
            var query = HttpUtility.ParseQueryString(url.Query);
            var start = DateTimeOffset.FromUnixTimeSeconds(long.Parse(query["start"]!));
            var days = Enumerable.Range(0, int.Parse(query["limit"]!))
                .Select(i => start.AddDays(i))
                .Where(day => day <= Now)
                .Select(day => FormattableString.Invariant(
                    $$"""{"timestamp":"{{day.ToUnixTimeSeconds()}}","open":"1","close":"{{PriceOn(DateOnly.FromDateTime(day.UtcDateTime))}}"}"""));
            return """{"data":{"pair":"X","ohlc":[""" + string.Join(",", days) + "]}}";
        }

        // The rate is the day of the month in cents. There is none in weekends.
        private static string Rates()
        {
            var days = Enumerable.Range(0, November.DayNumber - First.DayNumber + 1)
                .Select(First.AddDays)
                .Where(day => day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                .Select(day => $$"""
                    "{{day:yyyy-MM-dd}}":{"EUR":0.{{day.Day:00}}}
                    """);
            return """{"rates":{""" + string.Join(",", days) + "}}";
        }
    }
}
