namespace PortfolioExplainer.Portfolio;

public enum AssetClass
{
    Stock,
    Bond,
    Crypto,
    Cash,
}

/// <summary>Something a client can hold.</summary>
/// <param name="Currency">The currency it is priced in, which may differ from the portfolio's.</param>
public record Instrument(string Id, string Name, AssetClass AssetClass, string Currency)
{
    public static IReadOnlyList<Instrument> All { get; } =
    [
        new("ASML", "ASML", AssetClass.Stock, "EUR"),
        new("SHELL", "Shell", AssetClass.Stock, "EUR"),
        new("HEINEKEN", "Heineken", AssetClass.Stock, "EUR"),
        new("MSFT", "Microsoft", AssetClass.Stock, "USD"),
        new("AAPL", "Apple", AssetClass.Stock, "USD"),
        new("NVDA", "Nvidia", AssetClass.Stock, "USD"),
        new("WORLD", "World stock fund", AssetClass.Stock, "EUR"),
        new("EUGOV", "Euro government bond fund", AssetClass.Bond, "EUR"),
        new("EUCORP", "Euro corporate bond fund", AssetClass.Bond, "EUR"),
        new("BTC", "Bitcoin", AssetClass.Crypto, "USD"),
        new("ETH", "Ethereum", AssetClass.Crypto, "USD"),
        new("XRP", "XRP", AssetClass.Crypto, "USD"),
        new("ADA", "Cardano", AssetClass.Crypto, "USD"),
        new("CASH-EUR", "Cash", AssetClass.Cash, "EUR"),
    ];

    public static Instrument? Find(string id) => All.FirstOrDefault(i => i.Id == id);
}
