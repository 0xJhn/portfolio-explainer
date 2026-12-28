using Microsoft.Extensions.Logging;
using PortfolioExplainer.Application.Markets;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Infrastructure.MarketData.Bitstamp;
using PortfolioExplainer.Infrastructure.MarketData.Frankfurter;
using PortfolioExplainer.Infrastructure.MarketData.Sources;

namespace PortfolioExplainer.Infrastructure.MarketData;

public static class PriceLoader
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Loads the prices that the settings ask for. Runs once at startup: closing prices no longer change, and
    /// every request then works with the same figures.
    /// </summary>
    public static async Task<LoadedPrices> LoadAsync(
        PriceSettings settings, DateTimeOffset now, ILogger logger, HttpMessageHandler? handler = null)
    {
        // A month needs a price at its start too, so there is one more date than there are months.
        var sample = new SamplePriceSource(MonthEnds.Last(settings.Months + 1, now));
        switch (settings.Provider.ToLowerInvariant())
        {
            case "sample":
                return new LoadedPrices(sample, PriceOrigin.Sample);
            case "real":
                break;
            default:
                throw new InvalidOperationException($"Unknown Prices:Provider '{settings.Provider}'. Use Sample or Real.");
        }

        using var http = new HttpClient(handler ?? new HttpClientHandler());
        http.DefaultRequestHeaders.UserAgent.ParseAdd("dotnet-httpclient");
        using var limit = new CancellationTokenSource(TimeLimit);
        try
        {
            var real = await RealCryptoPriceSource.LoadAsync(
                new BitstampClient(http), new FrankfurterClient(http), sample, limit.Token);
            return new LoadedPrices(real, PriceOrigin.Real);
        }
        catch (Exception e)
        {
            // The app is still useful without real prices, as long as the page says so.
            logger.LogWarning(e, "Real crypto prices could not be loaded. Using invented prices until the next start");
            return new LoadedPrices(sample, PriceOrigin.SampleAfterFailure);
        }
    }
}
