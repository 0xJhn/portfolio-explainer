using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Domain.Attribution;

public interface IAttributionCalculator
{
    /// <summary>Splits a portfolio's return between two dates into what each holding contributed.</summary>
    AttributionReport Calculate(ClientPortfolio portfolio, DateOnly startDate, DateOnly endDate);
}
