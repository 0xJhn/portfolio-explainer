namespace PortfolioExplainer.Portfolio;

/// <summary>Fictional clients, so the app runs without a database.</summary>
public class SamplePortfolioStore : IPortfolioStore
{
    private static readonly ClientPortfolio[] Portfolios =
    [
        new("de-vries", "Family De Vries", "EUR",
        [
            new("ASML", "ASML", AssetClass.Stock, 40m, "EUR"),
            new("MSFT", "Microsoft", AssetClass.Stock, 50m, "USD"),
            new("BTC", "Bitcoin", AssetClass.Crypto, 0.2m, "USD"),
            new("ETH", "Ethereum", AssetClass.Crypto, 2m, "USD"),
            new("EUGOV", "Euro government bond fund", AssetClass.Bond, 600m, "EUR"),
            new("CASH-EUR", "Cash", AssetClass.Cash, 40_000m, "EUR"),
        ]),
        new("bakker", "J. Bakker", "EUR",
        [
            new("ASML", "ASML", AssetClass.Stock, 10m, "EUR"),
            new("BTC", "Bitcoin", AssetClass.Crypto, 0.02m, "USD"),
            new("EUGOV", "Euro government bond fund", AssetClass.Bond, 1_800m, "EUR"),
            new("CASH-EUR", "Cash", AssetClass.Cash, 15_000m, "EUR"),
        ]),
    ];

    public IReadOnlyList<ClientPortfolio> GetAll() => Portfolios;

    public ClientPortfolio? Find(string clientId) =>
        Portfolios.FirstOrDefault(p => string.Equals(p.ClientId, clientId, StringComparison.OrdinalIgnoreCase));
}
