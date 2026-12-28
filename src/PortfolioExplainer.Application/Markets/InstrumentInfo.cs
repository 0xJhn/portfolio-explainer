using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Markets;

/// <param name="StartPrice">What one unit cost in euros at the start of the month.</param>
public record InstrumentInfo(string Id, string Name, AssetClass AssetClass, decimal StartPrice);
