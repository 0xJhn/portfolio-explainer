using PortfolioExplainer.Domain.Markets;

namespace PortfolioExplainer.Application.Markets;

public interface IMarketService
{
    /// <summary>Months that can be reported on, oldest first.</summary>
    IReadOnlyList<Month> GetMonths();

    /// <summary>What a client can hold, with prices from the start of a month.</summary>
    IReadOnlyList<InstrumentInfo> GetInstruments(string monthId);

    /// <summary>Prices and returns of every instrument in every month.</summary>
    MarketHistory GetHistory();
}
