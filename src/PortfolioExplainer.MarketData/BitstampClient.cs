using System.Net.Http.Json;

namespace PortfolioExplainer.MarketData;

/// <summary>Reads daily crypto prices from the public Bitstamp API, which needs no account.</summary>
public class BitstampClient(HttpClient http)
{
    private const int MaxDaysPerRequest = 1000;

    /// <param name="pair">For example "btcusd".</param>
    public async Task<IReadOnlyDictionary<DateOnly, decimal>> GetClosingPricesAsync(
        string pair, DateOnly first, DateOnly last, CancellationToken cancellationToken)
    {
        var closing = new Dictionary<DateOnly, decimal>();
        for (var start = first; start <= last; start = start.AddDays(MaxDaysPerRequest))
        {
            var from = new DateTimeOffset(start, TimeOnly.MinValue, TimeSpan.Zero).ToUnixTimeSeconds();
            var response = await http.GetFromJsonAsync<Response>(
                $"https://www.bitstamp.net/api/v2/ohlc/{pair}/?step=86400&limit={MaxDaysPerRequest}&start={from}",
                cancellationToken);

            // Each entry covers one day in UTC and is dated at its start.
            foreach (var day in response?.Data?.Ohlc?.Where(d => d.Close > 0) ?? [])
            {
                closing[DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(day.Timestamp).UtcDateTime)] = day.Close;
            }
        }

        return closing;
    }

    private record Response(Data? Data);

    private record Data(Day[]? Ohlc);

    private record Day(long Timestamp, decimal Close);
}
