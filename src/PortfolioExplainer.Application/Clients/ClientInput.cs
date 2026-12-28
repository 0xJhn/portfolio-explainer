namespace PortfolioExplainer.Application.Clients;

public record ClientInput(string? Name, IReadOnlyList<HoldingInput?>? Holdings);
