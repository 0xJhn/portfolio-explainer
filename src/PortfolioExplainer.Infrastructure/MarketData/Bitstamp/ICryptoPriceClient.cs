namespace PortfolioExplainer.Infrastructure.MarketData.Bitstamp;

public interface ICryptoPriceClient
{
    /// <summary>The closing price of every day in a period, for as far as there is one.</summary>
    /// <param name="pair">For example "btcusd".</param>
    Task<IReadOnlyDictionary<DateOnly, decimal>> GetClosingPricesAsync(
        string pair, DateOnly first, DateOnly last, CancellationToken cancellationToken);
}
