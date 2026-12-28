namespace PortfolioExplainer.Infrastructure.Persistence.Rows;

internal class ClientRow
{
    public required string Id { get; init; }

    public required string Name { get; set; }

    public required string BaseCurrency { get; set; }

    public List<HoldingRow> Holdings { get; init; } = [];
}
