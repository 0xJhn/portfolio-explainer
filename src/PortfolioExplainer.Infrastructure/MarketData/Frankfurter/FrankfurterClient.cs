using System.Globalization;
using System.Net.Http.Json;

namespace PortfolioExplainer.Infrastructure.MarketData.Frankfurter;

/// <summary>Reads the European Central Bank's exchange rates through the free Frankfurter API.</summary>
public class FrankfurterClient(HttpClient http) : IExchangeRateClient
{
    public async Task<IReadOnlyDictionary<DateOnly, decimal>> GetDollarInEurosAsync(
        DateOnly first, DateOnly last, CancellationToken cancellationToken)
    {
        var response = await http.GetFromJsonAsync<Response>(
            $"https://api.frankfurter.dev/v1/{Iso(first)}..{Iso(last)}?base=USD&symbols=EUR", cancellationToken);

        return (response?.Rates ?? [])
            .Where(day => day.Value.GetValueOrDefault("EUR") > 0)
            .ToDictionary(day => day.Key, day => day.Value["EUR"]);
    }

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private record Response(Dictionary<DateOnly, Dictionary<string, decimal>>? Rates);
}
