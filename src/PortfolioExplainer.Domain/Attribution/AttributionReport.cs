namespace PortfolioExplainer.Domain.Attribution;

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
