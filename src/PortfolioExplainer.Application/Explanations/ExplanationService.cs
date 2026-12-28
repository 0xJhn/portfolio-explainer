using Microsoft.Extensions.Logging;
using PortfolioExplainer.Application.Explanations.Checks;
using PortfolioExplainer.Domain.Attribution;

namespace PortfolioExplainer.Application.Explanations;

/// <summary>Only lets a text through when its figures and directions agree with what our own code calculated.</summary>
public class ExplanationService(
    IExplanationGenerator generator, ILogger<ExplanationService> logger, TimeSpan? timeLimit = null)
    : IExplanationService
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

        var wrong = DirectionChecker.FindWrongDirections(text, report);
        if (wrong.Count > 0)
        {
            logger.LogWarning(
                "Rejected a text from {Source} with the wrong direction for: {Subjects}", generator.Source, string.Join(", ", wrong));
            return await FallBackAsync(FallbackReason.WrongDirection, []);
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
