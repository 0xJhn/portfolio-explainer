using PortfolioExplainer.Domain.Attribution;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Tests.Support;

/// <summary>One portfolio and one month with fixed prices, so tests can compare against figures checked by hand.</summary>
internal static class TestData
{
    public static readonly DateOnly Start = new(2026, 10, 31);
    public static readonly DateOnly End = new(2026, 11, 30);

    public static ClientPortfolio Portfolio { get; } = SampleClients.Create(0, _ => 1m, seed: 1).Single(c => c.ClientId == "de-vries");

    public static AttributionReport Report { get; } =
        new AttributionCalculator(new FixedPrices()).Calculate(Portfolio, Start, End);

    private class FixedPrices : IPriceSource
    {
        private static readonly Dictionary<string, (decimal Start, decimal End)> Prices = new()
        {
            ["ASML"] = (850m, 782m),
            ["MSFT"] = (500m, 485m),
            ["BTC"] = (100_000m, 90_000m),
            ["ETH"] = (3_500m, 3_000m),
            ["EUGOV"] = (50.00m, 50.40m),
            ["CASH-EUR"] = (1m, 1m),
        };

        public IReadOnlyList<DateOnly> ValuationDates => [Start, End];

        public decimal GetPrice(string instrumentId, DateOnly date) =>
            date == Start ? Prices[instrumentId].Start : Prices[instrumentId].End;

        public decimal GetExchangeRate(string from, string to, DateOnly date) =>
            from == to ? 1m : date == Start ? 0.860m : 0.850m;

        public bool IsInvented(string instrumentId) => true;
    }
}
