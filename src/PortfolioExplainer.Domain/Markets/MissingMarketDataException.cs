namespace PortfolioExplainer.Domain.Markets;

public class MissingMarketDataException(string item, DateOnly date)
    : Exception($"No market data for {item} on {date:yyyy-MM-dd}.");
