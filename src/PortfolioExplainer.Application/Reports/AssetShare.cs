using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Reports;

/// <param name="Percent">The part of the portfolio's value at the end of the month.</param>
public record AssetShare(AssetClass AssetClass, decimal Percent);
