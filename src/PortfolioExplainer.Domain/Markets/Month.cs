namespace PortfolioExplainer.Domain.Markets;

/// <param name="Id">For example "2026-11".</param>
/// <param name="Start">The last day of the month before, because that closing price is where the month starts.</param>
public record Month(string Id, DateOnly Start, DateOnly End);
