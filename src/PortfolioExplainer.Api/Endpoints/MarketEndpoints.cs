using PortfolioExplainer.Application.Markets;

namespace PortfolioExplainer.Api.Endpoints;

public static class MarketEndpoints
{
    public static RouteGroupBuilder MapMarket(this RouteGroupBuilder api)
    {
        var market = api.MapGroup("").WithTags("Market");

        market.MapGet("/prices", (PriceInfo prices) => prices)
            .WithSummary("Whether the prices are real or invented");

        market.MapGet("/months", (IMarketService service) => service.GetMonths())
            .WithSummary("Months that have a report, oldest first");

        market.MapGet("/instruments", (string month, IMarketService service) => service.GetInstruments(month))
            .WithSummary("What a client can hold, with prices at the start of the month")
            .ProducesProblem(StatusCodes.Status404NotFound);

        market.MapGet("/market", (IMarketService service) => service.GetHistory())
            .WithSummary("Prices and returns of every instrument in every month");

        return api;
    }
}
