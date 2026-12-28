namespace PortfolioExplainer.Application.Explanations;

/// <param name="Fallback">Why the template replaced the generator's text. Null when that text was used.</param>
/// <param name="RejectedFigures">The figures that made the generator's text unusable.</param>
public record ExplanationResult(
    string Text, string Source, FallbackReason? Fallback, IReadOnlyList<string> RejectedFigures);
