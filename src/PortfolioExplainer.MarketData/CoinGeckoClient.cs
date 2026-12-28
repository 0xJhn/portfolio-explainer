using System.Net.Http.Json;

namespace PortfolioExplainer.MarketData;

/// <summary>Reads historical prices from the CoinGecko API. The base address and API key belong to the HttpClient.</summary>
public class CoinGeckoClient(HttpClient http)
{
    /// <summary>One request for the whole period, because the free API accepts only a few per minute.</summary>
    /// <param name="currency">In lower case, such as "usd".</param>
    public async Task<IReadOnlyDictionary<DateOnly, decimal>> GetClosingPricesAsync(
        string coinId, string currency, DateOnly first, DateOnly last, CancellationToken cancellationToken)
    {
        // Daily prices are from 00:00 UTC, so the close of a day is the price at the start of the next day.
        var history = await http.GetFromJsonAsync<PriceHistory>(
            $"coins/{coinId}/market_chart/range?vs_currency={currency}&interval=daily" +
            $"&from={StartOfNextDay(first)}&to={StartOfNextDay(last)}",
            cancellationToken);

        var closing = new Dictionary<DateOnly, decimal>();
        foreach (var point in history?.Prices ?? [])
        {
            var time = DateTimeOffset.FromUnixTimeMilliseconds((long)point[0]);
            if (time.TimeOfDay == TimeSpan.Zero && point[1] > 0)
            {
                closing[DateOnly.FromDateTime(time.UtcDateTime).AddDays(-1)] = point[1];
            }
        }

        return closing;
    }

    private static long StartOfNextDay(DateOnly date) =>
        new DateTimeOffset(date.AddDays(1), TimeOnly.MinValue, TimeSpan.Zero).ToUnixTimeSeconds();

    /// <param name="Prices">Pairs of a time in milliseconds and a price.</param>
    private record PriceHistory(decimal[][]? Prices);
}
