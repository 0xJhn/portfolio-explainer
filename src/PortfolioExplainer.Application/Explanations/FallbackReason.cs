namespace PortfolioExplainer.Application.Explanations;

public enum FallbackReason
{
    /// <summary>The text contained figures that were not calculated.</summary>
    UnknownFigures,

    /// <summary>The text said that something rose when it fell, or the other way round.</summary>
    WrongDirection,

    /// <summary>The generator failed, took too long or returned nothing.</summary>
    Unavailable,
}
