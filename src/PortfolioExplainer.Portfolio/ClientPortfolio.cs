namespace PortfolioExplainer.Portfolio;

/// <param name="Quantity">Number of units. For cash this is the amount.</param>
public record Holding(Instrument Instrument, decimal Quantity);

public record ClientPortfolio(string ClientId, string ClientName, string BaseCurrency, IReadOnlyList<Holding> Holdings);
