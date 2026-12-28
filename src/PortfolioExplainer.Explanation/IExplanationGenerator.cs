using PortfolioExplainer.Analysis;

namespace PortfolioExplainer.Explanation;

/// <summary>Turns a calculated report into plain language. An AI model plugs in here.</summary>
public interface IExplanationGenerator
{
    /// <summary>Shown to the reader, so they know who wrote the text.</summary>
    string Source { get; }

    Task<string> GenerateAsync(AttributionReport report, CancellationToken cancellationToken);
}
