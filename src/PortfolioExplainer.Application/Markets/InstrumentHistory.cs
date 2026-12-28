using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Markets;

/// <summary>How one instrument moved. The lists line up with the months of the <see cref="MarketHistory"/>.</summary>
/// <param name="Invented">Whether the prices are made up.</param>
/// <param name="StartPrice">The price in euros at the start of the first month.</param>
/// <param name="Prices">The price in euros at the end of each month.</param>
/// <param name="MonthReturns">The change in percent during each month.</param>
/// <param name="YearReturns">The change in percent over the twelve months up to each month. Null while there is no full year.</param>
public record InstrumentHistory(
    string Id,
    string Name,
    AssetClass AssetClass,
    string Currency,
    bool Invented,
    decimal StartPrice,
    IReadOnlyList<decimal> Prices,
    IReadOnlyList<decimal> MonthReturns,
    IReadOnlyList<decimal?> YearReturns);
