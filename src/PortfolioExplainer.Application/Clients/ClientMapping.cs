using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Clients;

internal static class ClientMapping
{
    private const string BaseCurrency = "EUR";

    /// <param name="input">Must have passed <see cref="ClientValidator"/>.</param>
    public static ClientPortfolio ToPortfolio(this ClientInput input, string id) => new(
        id,
        input.Name!.Trim(),
        BaseCurrency,
        input.Holdings!.Select(h => new Holding(Instrument.Find(h!.InstrumentId!)!, h.Quantity)).ToList());

    public static ClientDetails ToDetails(this ClientPortfolio portfolio) =>
        new(portfolio.ClientId, portfolio.ClientName, portfolio.Holdings.ToInput());

    public static IReadOnlyList<HoldingInput> ToInput(this IEnumerable<Holding> holdings) =>
        holdings.Select(h => new HoldingInput(h.Instrument.Id, h.Quantity)).ToList();
}
