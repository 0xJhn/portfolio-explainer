namespace PortfolioExplainer.MarketData;

/// <summary>
/// Real closing prices for crypto and the real USD/EUR rate. Everything else comes from another source.
/// All prices are loaded up front, so a return never mixes a real price with an invented one.
/// </summary>
public class CoinGeckoPriceSource : IPriceSource
{
    private readonly IPriceSource others;
    private readonly Dictionary<string, IReadOnlyDictionary<DateOnly, decimal>> dollarPrices;
    private readonly IReadOnlyDictionary<DateOnly, decimal> bitcoinInEuros;

    private CoinGeckoPriceSource(
        IPriceSource others,
        Dictionary<string, IReadOnlyDictionary<DateOnly, decimal>> dollarPrices,
        IReadOnlyDictionary<DateOnly, decimal> bitcoinInEuros)
    {
        this.others = others;
        this.dollarPrices = dollarPrices;
        this.bitcoinInEuros = bitcoinInEuros;
    }

    public IReadOnlyList<DateOnly> ValuationDates => others.ValuationDates;

    /// <summary>Loads the prices for every valuation date of <paramref name="others"/>, or fails.</summary>
    public static async Task<CoinGeckoPriceSource> LoadAsync(
        CoinGeckoClient client, IPriceSource others, CancellationToken cancellationToken)
    {
        return new CoinGeckoPriceSource(
            others,
            new() { ["BTC"] = await Load("bitcoin", "usd"), ["ETH"] = await Load("ethereum", "usd") },
            await Load("bitcoin", "eur"));

        async Task<IReadOnlyDictionary<DateOnly, decimal>> Load(string coinId, string currency)
        {
            var dates = others.ValuationDates;
            var prices = await client.GetClosingPricesAsync(coinId, currency, dates[0], dates[^1], cancellationToken);
            foreach (var date in dates.Where(d => !prices.ContainsKey(d)))
            {
                throw new MissingMarketDataException($"{coinId} in {currency}", date);
            }

            return prices;
        }
    }

    public decimal GetPrice(string instrumentId, DateOnly date) =>
        dollarPrices.TryGetValue(instrumentId, out var prices)
            ? Lookup(prices, instrumentId, date)
            : others.GetPrice(instrumentId, date);

    // The same coin at the same moment in both currencies gives the rate CoinGecko used.
    public decimal GetExchangeRate(string from, string to, DateOnly date) =>
        (from, to) == ("USD", "EUR")
            ? Lookup(bitcoinInEuros, "USD/EUR", date) / GetPrice("BTC", date)
            : others.GetExchangeRate(from, to, date);

    private static decimal Lookup(IReadOnlyDictionary<DateOnly, decimal> prices, string label, DateOnly date) =>
        prices.TryGetValue(date, out var price) ? price : throw new MissingMarketDataException(label, date);
}
