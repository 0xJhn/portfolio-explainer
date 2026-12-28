namespace PortfolioExplainer.Application.Reports;

/// <summary>The holding that moved a portfolio the most, up or down.</summary>
public record TopMover(string InstrumentId, string Name, decimal ContributionPoints);
