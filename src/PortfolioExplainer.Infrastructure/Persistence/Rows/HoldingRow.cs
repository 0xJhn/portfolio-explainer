namespace PortfolioExplainer.Infrastructure.Persistence.Rows;

internal class HoldingRow
{
    public required string ClientId { get; init; }

    public required string InstrumentId { get; init; }

    /// <summary>The order in which the holdings were entered.</summary>
    public int Position { get; set; }

    public decimal Quantity { get; set; }
}
