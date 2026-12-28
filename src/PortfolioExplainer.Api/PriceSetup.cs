using PortfolioExplainer.MarketData;

namespace PortfolioExplainer.Api;

public class PriceSettings
{
    /// <summary>"CoinGecko" for real crypto prices, or "Sample" to work offline with invented ones.</summary>
    public string Provider { get; init; } = "Sample";

    public Uri Endpoint { get; init; } = new("https://api.coingecko.com/api/v3/");

    /// <summary>Optional. A free key only raises the number of requests CoinGecko accepts.</summary>
    public string? ApiKey { get; init; }
}

public enum PriceOrigin
{
    Sample,

    /// <summary>Crypto and exchange rates are real, the rest is invented.</summary>
    CoinGecko,

    /// <summary>Real prices were asked for but could not be loaded, so everything is invented.</summary>
    SampleAfterFailure,
}

public record LoadedPrices(IPriceSource Source, PriceOrigin Origin);

public static class PriceSetup
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Loads the prices that the settings ask for. Runs once at startup: closing prices no longer change, and
    /// every request then works with the same figures.
    /// </summary>
    public static async Task<LoadedPrices> LoadAsync(
        PriceSettings settings, ILogger logger, HttpMessageHandler? handler = null)
    {
        var sample = new SamplePriceSource();
        switch (settings.Provider.ToLowerInvariant())
        {
            case "sample":
                return new LoadedPrices(sample, PriceOrigin.Sample);
            case "coingecko":
                break;
            default:
                throw new InvalidOperationException(
                    $"Unknown Prices:Provider '{settings.Provider}'. Use Sample or CoinGecko.");
        }

        using var http = new HttpClient(handler ?? new HttpClientHandler()) { BaseAddress = settings.Endpoint };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("dotnet-httpclient");
        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            http.DefaultRequestHeaders.Add("x-cg-demo-api-key", settings.ApiKey);
        }

        using var limit = new CancellationTokenSource(TimeLimit);
        try
        {
            var real = await CoinGeckoPriceSource.LoadAsync(new CoinGeckoClient(http), sample, limit.Token);
            return new LoadedPrices(real, PriceOrigin.CoinGecko);
        }
        catch (Exception e)
        {
            // The app is still useful without real prices, as long as the page says so.
            logger.LogWarning(e, "Real crypto prices could not be loaded. Using invented prices until the next start");
            return new LoadedPrices(sample, PriceOrigin.SampleAfterFailure);
        }
    }
}
