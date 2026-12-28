namespace PortfolioExplainer.Application.Markets;

public enum PriceOrigin
{
    Sample,

    /// <summary>Crypto and exchange rates are real, the rest is invented.</summary>
    Real,

    /// <summary>Real prices were asked for but could not be loaded, so everything is invented.</summary>
    SampleAfterFailure,
}
