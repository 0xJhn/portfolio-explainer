namespace PortfolioExplainer.Application.Reports;

/// <param name="Mover">Null when no holding moved.</param>
/// <param name="Trend">The portfolio's value at the end of the last months, oldest first.</param>
public record ClientResult(
    string ClientId,
    string Name,
    decimal Value,
    decimal Change,
    decimal ReturnPercent,
    TopMover? Mover,
    IReadOnlyList<AssetShare> Allocation,
    IReadOnlyList<decimal> Trend);
