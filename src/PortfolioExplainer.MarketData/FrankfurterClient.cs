using System.Globalization;
using System.Net.Http.Json;

namespace PortfolioExplainer.MarketData;

/// <summary>Reads the European Central Bank's exchange rates through the free Frankfurter API.</summary>
public class FrankfurterClient(HttpClient http)
{
    /// <summary>What one dollar was worth in euros, on every day that the bank published a rate.</summary>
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
