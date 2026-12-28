using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Infrastructure.MarketData.Bitstamp;
using PortfolioExplainer.Infrastructure.MarketData.Frankfurter;

namespace PortfolioExplainer.Infrastructure.MarketData.Sources;

/// <summary>
/// Real closing prices for crypto and the real USD/EUR rate. Everything else comes from another source.
/// All prices are loaded up front, so a return never mixes a real price with an invented one.
/// </summary>
public class RealCryptoPriceSource : IPriceSource
{
    /// <summary>The bank publishes no rate in weekends and on holidays, so look back a few days.</summary>
    private const int MaxDaysWithoutRate = 7;

    private static readonly Dictionary<string, string> Pairs = new()
    {
        ["BTC"] = "btcusd",
        ["ETH"] = "ethusd",
        ["XRP"] = "xrpusd",
        ["ADA"] = "adausd",
    };

    private readonly IPriceSource others;
    private readonly Dictionary<(string InstrumentId, DateOnly Date), decimal> prices;
    private readonly Dictionary<DateOnly, decimal> dollarInEuros;

    private RealCryptoPriceSource(
        IPriceSource others,
        Dictionary<(string, DateOnly), decimal> prices,
        Dictionary<DateOnly, decimal> dollarInEuros)
    {
        this.others = others;
        this.prices = prices;
        this.dollarInEuros = dollarInEuros;
    }

    public IReadOnlyList<DateOnly> ValuationDates => others.ValuationDates;

    /// <summary>Loads the prices for every valuation date of <paramref name="others"/>, or fails.</summary>
    public static async Task<RealCryptoPriceSource> LoadAsync(
        ICryptoPriceClient crypto, IExchangeRateClient exchangeRates, IPriceSource others, CancellationToken cancellationToken)
    {
        var dates = others.ValuationDates;

        var loadingRates = exchangeRates
            .GetDollarInEurosAsync(dates[0].AddDays(-MaxDaysWithoutRate), dates[^1], cancellationToken);
        var loadingCoins = Pairs.Select(async pair => (
            InstrumentId: pair.Key,
            Closing: await crypto.GetClosingPricesAsync(pair.Value, dates[0], dates[^1], cancellationToken)));

        var coins = await Task.WhenAll(loadingCoins);
        var rates = await loadingRates;

        var prices = new Dictionary<(string, DateOnly), decimal>();
        foreach (var (instrumentId, closing) in coins)
        {
            foreach (var date in dates)
            {
                prices[(instrumentId, date)] = closing.TryGetValue(date, out var price)
                    ? price
                    : throw new MissingMarketDataException(instrumentId, date);
            }
        }

        return new RealCryptoPriceSource(others, prices, dates.ToDictionary(d => d, d => LatestRate(rates, d)));
    }

    public decimal GetPrice(string instrumentId, DateOnly date) =>
        !Pairs.ContainsKey(instrumentId) ? others.GetPrice(instrumentId, date)
        : prices.TryGetValue((instrumentId, date), out var price) ? price
        : throw new MissingMarketDataException(instrumentId, date);

    public decimal GetExchangeRate(string from, string to, DateOnly date) =>
        (from, to) != ("USD", "EUR") ? others.GetExchangeRate(from, to, date)
        : dollarInEuros.TryGetValue(date, out var rate) ? rate
        : throw new MissingMarketDataException("USD/EUR", date);

    public bool IsInvented(string instrumentId) => !Pairs.ContainsKey(instrumentId) && others.IsInvented(instrumentId);

    private static decimal LatestRate(IReadOnlyDictionary<DateOnly, decimal> rates, DateOnly date)
    {
        for (var daysBack = 0; daysBack <= MaxDaysWithoutRate; daysBack++)
        {
            if (rates.TryGetValue(date.AddDays(-daysBack), out var rate))
            {
                return rate;
            }
        }

        throw new MissingMarketDataException("USD/EUR", date);
    }
}
