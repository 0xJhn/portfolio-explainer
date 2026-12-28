using PortfolioExplainer.Application.Explanations;
using PortfolioExplainer.Domain.Attribution;

namespace PortfolioExplainer.Application.Reports;

/// <summary>Reports on portfolios. Throws when a client or month does not exist.</summary>
public interface IReportService
{
    /// <summary>What each holding contributed to the portfolio's return.</summary>
    Task<AttributionReport> GetAttributionAsync(string clientId, string monthId, CancellationToken cancellationToken);

    /// <summary>The same figures in words.</summary>
    Task<ExplanationResult> GetExplanationAsync(string clientId, string monthId, CancellationToken cancellationToken);

    /// <summary>The portfolio's result in every month, oldest first, with the holdings as they are now.</summary>
    Task<IReadOnlyList<MonthResult>> GetHistoryAsync(string clientId, CancellationToken cancellationToken);

    Task<BookOverview> GetOverviewAsync(string monthId, CancellationToken cancellationToken);
}
