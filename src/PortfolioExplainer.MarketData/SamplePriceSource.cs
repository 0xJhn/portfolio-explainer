namespace PortfolioExplainer.MarketData;

/// <summary>Invented month-end prices. They are not real quotes.</summary>
public class SamplePriceSource : IPriceSource
{
    private static readonly DateOnly[] Dates = [new(2026, 9, 30), new(2026, 10, 31), new(2026, 11, 30)];

    // One value per date above.
    private static readonly Dictionary<string, decimal[]> Prices = new()
    {
        ["ASML"] = [800m, 850m, 782m],
        ["MSFT"] = [490m, 500m, 485m],
        ["BTC"] = [92_000m, 100_000m, 90_000m],
        ["ETH"] = [3_250m, 3_500m, 3_000m],
        ["EUGOV"] = [50.10m, 50.00m, 50.40m],
        ["CASH-EUR"] = [1m, 1m, 1m],
    };

    private static readonly Dictionary<(string From, string To), decimal[]> ExchangeRates = new()
    {
        [("USD", "EUR")] = [0.855m, 0.860m, 0.850m],
    };

    public IReadOnlyList<DateOnly> ValuationDates => Dates;

    public decimal GetPrice(string instrumentId, DateOnly date) => Lookup(Prices, instrumentId, instrumentId, date);

    public decimal GetExchangeRate(string from, string to, DateOnly date) =>
        from == to ? 1m : Lookup(ExchangeRates, (from, to), $"{from}/{to}", date);

    private static decimal Lookup<TKey>(Dictionary<TKey, decimal[]> data, TKey key, string label, DateOnly date)
        where TKey : notnull
    {
        var index = Array.IndexOf(Dates, date);
        return index >= 0 && data.TryGetValue(key, out var values)
            ? values[index]
            : throw new MissingMarketDataException(label, date);
    }
}
