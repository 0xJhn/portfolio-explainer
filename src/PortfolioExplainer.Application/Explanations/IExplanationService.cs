using PortfolioExplainer.Domain.Attribution;

namespace PortfolioExplainer.Application.Explanations;

public interface IExplanationService
{
    /// <summary>Always gives a text. When the generator's text cannot be trusted, a fixed template replaces it.</summary>
    Task<ExplanationResult> ExplainAsync(AttributionReport report, CancellationToken cancellationToken);
}
