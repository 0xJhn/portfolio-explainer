namespace PortfolioExplainer.Domain.Portfolios;

public record ClientPortfolio(string ClientId, string ClientName, string BaseCurrency, IReadOnlyList<Holding> Holdings);
