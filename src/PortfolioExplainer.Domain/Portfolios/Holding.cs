namespace PortfolioExplainer.Domain.Portfolios;

/// <param name="Quantity">Number of units. For cash this is the amount.</param>
public record Holding(Instrument Instrument, decimal Quantity);
