using PortfolioExplainer.Application.Clients;
using PortfolioExplainer.Application.Common;
using PortfolioExplainer.Application.Explanations;
using PortfolioExplainer.Domain.Attribution;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Reports;

public class ReportService(
    IPortfolioStore store, IPriceSource prices, IAttributionCalculator calculator, IExplanationService explanations)
    : IReportService
{
    private const int TrendMonths = 12;

    public async Task<AttributionReport> GetAttributionAsync(
        string clientId, string monthId, CancellationToken cancellationToken)
    {
        var month = prices.RequireMonth(monthId);
        var portfolio = await store.RequireAsync(clientId, cancellationToken);
        return calculator.Calculate(portfolio, month.Start, month.End);
    }

    public async Task<ExplanationResult> GetExplanationAsync(
        string clientId, string monthId, CancellationToken cancellationToken) =>
        await explanations.ExplainAsync(
            await GetAttributionAsync(clientId, monthId, cancellationToken), cancellationToken);

    public async Task<IReadOnlyList<MonthResult>> GetHistoryAsync(string clientId, CancellationToken cancellationToken)
    {
        var portfolio = await store.RequireAsync(clientId, cancellationToken);
        var values = prices.ValuationDates.Select(date => prices.ValueOf(portfolio, date)).ToList();
        return prices.GetMonths()
            .Select((month, i) => new MonthResult(
                month.Id, Money(values[i]), Money(values[i + 1]), Percent(values[i + 1] - values[i], values[i])))
            .ToList();
    }

    public async Task<BookOverview> GetOverviewAsync(string monthId, CancellationToken cancellationToken)
    {
        var month = prices.RequireMonth(monthId);
        var trendDates = prices.ValuationDates.Where(date => date <= month.End).TakeLast(TrendMonths).ToList();
        var portfolios = await store.GetAllAsync(cancellationToken);
        var reports = portfolios.Select(p => calculator.Calculate(p, month.Start, month.End)).ToList();

        var change = reports.Sum(r => r.Change);
        return new BookOverview(
            month.Id,
            Money(reports.Sum(r => r.EndValue)),
            Money(change),
            Percent(change, reports.Sum(r => r.StartValue)),
            Allocate(reports.SelectMany(r => r.Contributions)),
            portfolios.Zip(reports, (portfolio, report) => Summarize(portfolio, report, trendDates)).ToList());
    }

    private ClientResult Summarize(ClientPortfolio portfolio, AttributionReport report, List<DateOnly> trendDates)
    {
        var mover = report.Contributions.MaxBy(c => Math.Abs(c.ContributionPoints));
        return new ClientResult(
            report.ClientId,
            report.ClientName,
            Money(report.EndValue),
            Money(report.Change),
            Math.Round(report.ReturnPercent, 4),
            mover is null or { Change: 0 }
                ? null
                : new TopMover(mover.InstrumentId, mover.Name, Math.Round(mover.ContributionPoints, 4)),
            Allocate(report.Contributions),
            trendDates.Select(date => Money(prices.ValueOf(portfolio, date))).ToList());
    }

    /// <summary>The share of every asset class, in a fixed order so that bars can be compared.</summary>
    private static List<AssetShare> Allocate(IEnumerable<HoldingContribution> holdings)
    {
        var values = holdings.GroupBy(h => h.AssetClass).ToDictionary(g => g.Key, g => g.Sum(h => h.EndValue));
        var total = values.Values.Sum();
        return Enum.GetValues<AssetClass>()
            .Select(c => new AssetShare(c, Percent(values.GetValueOrDefault(c), total)))
            .ToList();
    }

    private static decimal Percent(decimal part, decimal whole) => whole == 0 ? 0 : Math.Round(part / whole * 100, 4);

    private static decimal Money(decimal value) => Math.Round(value, 2);
}
