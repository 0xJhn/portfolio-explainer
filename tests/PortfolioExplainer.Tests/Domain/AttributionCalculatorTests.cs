using PortfolioExplainer.Domain.Attribution;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;
using PortfolioExplainer.Infrastructure.MarketData.Sources;
using PortfolioExplainer.Tests.Support;

namespace PortfolioExplainer.Tests.Domain;

public class AttributionCalculatorTests
{
    private static readonly DateOnly Start = new(2026, 10, 31);
    private static readonly DateOnly End = new(2026, 11, 30);

    [Fact]
    public void Matches_a_hand_calculated_example()
    {
        var prices = new FakePrices()
            .Price("STOCK", 100m, 92m)
            .Price("COIN", 1_000m, 880m)
            .Price("CASH", 1m, 1m);
        var portfolio = Portfolio(
            Hold("STOCK", AssetClass.Stock, 300m, "EUR"),
            Hold("COIN", AssetClass.Crypto, 15m, "EUR"),
            Hold("CASH", AssetClass.Cash, 55_000m, "EUR"));

        var report = new AttributionCalculator(prices).Calculate(portfolio, Start, End);

        Assert.Equal(100_000m, report.StartValue);
        Assert.Equal(-4_200m, report.Change);
        Assert.Equal(-4.2m, report.ReturnPercent);
        Assert.Equal(["STOCK", "COIN", "CASH"], report.Contributions.Select(c => c.InstrumentId));
        Assert.Equal([-2.4m, -1.8m, 0m], report.Contributions.Select(c => c.ContributionPoints));
        Assert.Equal([-8m, -12m, 0m], report.Contributions.Select(c => c.ReturnPercent));
    }

    [Fact]
    public void Separates_price_from_currency()
    {
        var prices = new FakePrices().Price("COIN", 100m, 110m).Rate(0.90m, 0.80m);
        var portfolio = Portfolio(Hold("COIN", AssetClass.Crypto, 10m, "USD"));

        var coin = Assert.Single(new AttributionCalculator(prices).Calculate(portfolio, Start, End).Contributions);

        Assert.Equal(90m, coin.PriceEffect);
        Assert.Equal(-110m, coin.CurrencyEffect);
        Assert.Equal(-20m, coin.Change);
    }

    [Fact]
    public void Contributions_add_up_to_the_portfolio_return()
    {
        var report = TestData.Report;

        Assert.Equal(report.ReturnPercent, report.Contributions.Sum(c => c.ContributionPoints), 10);
        Assert.All(report.Contributions, c => Assert.Equal(c.Change, c.PriceEffect + c.CurrencyEffect));
    }

    [Fact]
    public void Refuses_to_guess_a_missing_price()
    {
        var portfolio = Portfolio(Hold("UNKNOWN", AssetClass.Stock, 1m, "EUR"));

        Assert.Throws<MissingMarketDataException>(
            () => new AttributionCalculator(new SamplePriceSource([Start, End])).Calculate(portfolio, Start, End));
    }

    [Fact]
    public void Rejects_an_empty_portfolio() =>
        Assert.Throws<InvalidOperationException>(
            () => new AttributionCalculator(new SamplePriceSource([Start, End])).Calculate(Portfolio(), Start, End));

    private static Holding Hold(string id, AssetClass assetClass, decimal quantity, string currency) =>
        new(new Instrument(id, id, assetClass, currency), quantity);

    private static ClientPortfolio Portfolio(params Holding[] holdings) => new("test", "Test", "EUR", holdings);

    private class FakePrices : IPriceSource
    {
        private readonly Dictionary<string, (decimal Start, decimal End)> prices = [];
        private (decimal Start, decimal End) rate = (1m, 1m);

        public IReadOnlyList<DateOnly> ValuationDates => [Start, End];

        public FakePrices Price(string id, decimal start, decimal end)
        {
            prices[id] = (start, end);
            return this;
        }

        public FakePrices Rate(decimal start, decimal end)
        {
            rate = (start, end);
            return this;
        }

        public decimal GetPrice(string instrumentId, DateOnly date) =>
            date == Start ? prices[instrumentId].Start : prices[instrumentId].End;

        public decimal GetExchangeRate(string from, string to, DateOnly date) =>
            from == to ? 1m : date == Start ? rate.Start : rate.End;

        public bool IsInvented(string instrumentId) => true;
    }
}
