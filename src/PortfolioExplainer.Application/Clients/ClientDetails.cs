namespace PortfolioExplainer.Application.Clients;

public record ClientDetails(string Id, string Name, IReadOnlyList<HoldingInput> Holdings);
