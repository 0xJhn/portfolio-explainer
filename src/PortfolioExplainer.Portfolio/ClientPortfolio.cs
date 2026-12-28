namespace PortfolioExplainer.Portfolio;

public enum AssetClass
{
    Stock,
    Bond,
    Crypto,
    Cash,
}

/// <param name="Currency">The currency the instrument is priced in, which may differ from the portfolio's.</param>
public record Holding(string InstrumentId, string Name, AssetClass AssetClass, decimal Quantity, string Currency);

public record ClientPortfolio(string ClientId, string ClientName, string BaseCurrency, IReadOnlyList<Holding> Holdings);

public interface IPortfolioStore
{
    IReadOnlyList<ClientPortfolio> GetAll();

    ClientPortfolio? Find(string clientId);
}
