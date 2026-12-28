using PortfolioExplainer.Portfolio;

namespace PortfolioExplainer.Analysis;

/// <summary>What one holding did to the portfolio. Amounts are in the portfolio's base currency.</summary>
/// <param name="ReturnPercent">The holding's own return, including currency movement.</param>
/// <param name="ContributionPoints">Percentage points this holding added to the portfolio's return.</param>
/// <param name="PriceEffect">The part of <paramref name="Change"/> caused by the instrument's price.</param>
/// <param name="CurrencyEffect">The part of <paramref name="Change"/> caused by the exchange rate.</param>
public record HoldingContribution(
    string InstrumentId,
    string Name,
    AssetClass AssetClass,
    decimal StartValue,
    decimal EndValue,
    decimal Change,
    decimal ReturnPercent,
    decimal ContributionPoints,
    decimal PriceEffect,
    decimal CurrencyEffect);

/// <param name="Contributions">Ordered from the largest loss to the largest gain.</param>
public record AttributionReport(
    string ClientId,
    string ClientName,
    string BaseCurrency,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal StartValue,
    decimal EndValue,
    decimal Change,
    decimal ReturnPercent,
    IReadOnlyList<HoldingContribution> Contributions);
