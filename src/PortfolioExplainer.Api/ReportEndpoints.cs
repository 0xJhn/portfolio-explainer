using PortfolioExplainer.Analysis;
using PortfolioExplainer.Explanation;
using PortfolioExplainer.MarketData;
using PortfolioExplainer.Portfolio;

namespace PortfolioExplainer.Api;

public record PriceInfo(PriceOrigin Origin);

public static class ReportEndpoints
{
    public static void MapReports(this RouteGroupBuilder api, PriceOrigin priceOrigin)
    {
        // Lets the page say which prices are real.
        api.MapGet("/prices", () => new PriceInfo(priceOrigin));

        api.MapGet("/months", (IPriceSource prices) => prices.GetMonths());

        api.MapGet("/clients/{clientId}/attribution", async (
            string clientId, string month, IPortfolioStore store, IPriceSource prices, AttributionCalculator calculator,
            CancellationToken cancellationToken) =>
            await BuildReportAsync(clientId, month, store, prices, calculator, cancellationToken) is { } report
                ? Results.Ok(report)
                : Results.NotFound());

        // Separate from the figures, so a slow AI model never holds them up.
        api.MapGet("/clients/{clientId}/explanation", async (
            string clientId, string month, IPortfolioStore store, IPriceSource prices, AttributionCalculator calculator,
            ExplanationService explanations, CancellationToken cancellationToken) =>
            await BuildReportAsync(clientId, month, store, prices, calculator, cancellationToken) is { } report
                ? Results.Ok(await explanations.ExplainAsync(report, cancellationToken))
                : Results.NotFound());
    }

    private static async Task<AttributionReport?> BuildReportAsync(
        string clientId, string monthId, IPortfolioStore store, IPriceSource prices, AttributionCalculator calculator,
        CancellationToken cancellationToken) =>
        prices.FindMonth(monthId) is { } month && await store.FindAsync(clientId, cancellationToken) is { } portfolio
            ? calculator.Calculate(portfolio, month.Start, month.End)
            : null;
}
