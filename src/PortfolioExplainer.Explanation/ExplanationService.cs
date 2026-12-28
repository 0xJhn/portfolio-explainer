using PortfolioExplainer.Analysis;

namespace PortfolioExplainer.Explanation;

/// <param name="RejectedFigures">Figures that made the first text unusable. Empty when it was accepted.</param>
public record ExplanationResult(string Text, string Source, IReadOnlyList<string> RejectedFigures);

/// <summary>Only lets a text through when every figure in it was calculated by our own code.</summary>
public class ExplanationService(IExplanationGenerator generator)
{
    private readonly TemplateExplanationGenerator fallback = new();

    public async Task<ExplanationResult> ExplainAsync(AttributionReport report, CancellationToken cancellationToken)
    {
        var text = await generator.GenerateAsync(report, cancellationToken);
        var unknown = FigureChecker.FindUnknownFigures(text, report);

        return unknown.Count == 0
            ? new ExplanationResult(text, generator.Source, [])
            : new ExplanationResult(await fallback.GenerateAsync(report, cancellationToken), fallback.Source, unknown);
    }
}
