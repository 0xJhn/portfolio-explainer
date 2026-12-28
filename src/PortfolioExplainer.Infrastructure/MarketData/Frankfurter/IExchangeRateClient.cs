namespace PortfolioExplainer.Infrastructure.MarketData.Frankfurter;

public interface IExchangeRateClient
{
    /// <summary>What one dollar was worth in euros, on every day that a rate was published.</summary>
    Task<IReadOnlyDictionary<DateOnly, decimal>> GetDollarInEurosAsync(
        DateOnly first, DateOnly last, CancellationToken cancellationToken);
}
