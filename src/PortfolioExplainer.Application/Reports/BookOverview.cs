namespace PortfolioExplainer.Application.Reports;

/// <summary>All clients together in one month.</summary>
public record BookOverview(
    string Month,
    decimal Value,
    decimal Change,
    decimal ReturnPercent,
    IReadOnlyList<AssetShare> Allocation,
    IReadOnlyList<ClientResult> Clients);
