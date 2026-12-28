using Microsoft.Extensions.Logging;
using PortfolioExplainer.Analysis;

namespace PortfolioExplainer.Explanation;

public enum FallbackReason
{
    /// <summary>The text contained figures that were not calculated.</summary>
    UnknownFigures,

    /// <summary>The generator failed, took too long or returned nothing.</summary>
    Unavailable,
}

/// <param name="Fallback">Why the template replaced the generator's text. Null when that text was used.</param>
/// <param name="RejectedFigures">The figures that made the generator's text unusable.</param>
public record ExplanationResult(
    string Text, string Source, FallbackReason? Fallback, IReadOnlyList<string> RejectedFigures);

/// <summary>Only lets a text through when every figure in it was calculated by our own code.</summary>
public class ExplanationService(
    IExplanationGenerator generator, ILogger<ExplanationService> logger, TimeSpan? timeLimit = null)
{
    // Long enough for a local model that still has to load.
    private readonly TimeSpan timeLimit = timeLimit ?? TimeSpan.FromSeconds(60);
    private readonly TemplateExplanationGenerator template = new();

    public async Task<ExplanationResult> ExplainAsync(AttributionReport report, CancellationToken cancellationToken)
    {
        var text = await TryGenerateAsync(report, cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            return await FallBackAsync(FallbackReason.Unavailable, []);
        }

        var unknown = FigureChecker.FindUnknownFigures(text, report);
        if (unknown.Count > 0)
        {
            logger.LogWarning(
                "Rejected a text from {Source} with unknown figures: {Figures}", generator.Source, string.Join(", ", unknown));
            return await FallBackAsync(FallbackReason.UnknownFigures, unknown);
        }

        return new ExplanationResult(text, generator.Source, null, []);

        async Task<ExplanationResult> FallBackAsync(FallbackReason reason, IReadOnlyList<string> rejected) =>
            new(await template.GenerateAsync(report, cancellationToken), template.Source, reason, rejected);
    }

    private async Task<string?> TryGenerateAsync(AttributionReport report, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeLimit);

        try
        {
            return await generator.GenerateAsync(report, limit.Token);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            // Any failure here has the same answer: the reader still gets an explanation.
            logger.LogWarning(e, "{Source} could not write an explanation", generator.Source);
            return null;
        }
    }
}
