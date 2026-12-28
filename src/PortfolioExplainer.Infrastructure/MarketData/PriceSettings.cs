namespace PortfolioExplainer.Infrastructure.MarketData;

public class PriceSettings
{
    /// <summary>"Real" for real crypto prices, or "Sample" to work offline with invented ones.</summary>
    public string Provider { get; init; } = "Sample";

    /// <summary>How many months clients can look back.</summary>
    public int Months { get; init; } = 60;
}
