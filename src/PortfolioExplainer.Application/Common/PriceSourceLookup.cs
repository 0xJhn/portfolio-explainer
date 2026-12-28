using PortfolioExplainer.Domain.Markets;

namespace PortfolioExplainer.Application.Common;

internal static class PriceSourceLookup
{
    public static Month RequireMonth(this IPriceSource prices, string id) =>
        prices.FindMonth(id) ?? throw new NotFoundException($"There are no prices for the month '{id}'. Use a month such as 2026-11.");
}
