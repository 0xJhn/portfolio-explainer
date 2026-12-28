using PortfolioExplainer.Application.Common;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Markets;

/// <summary>Prices are fixed while the app runs, so the history is only worked out once.</summary>
public class MarketService(IPriceSource prices) : IMarketService
{
    private const string Currency = "EUR";
    private const int MonthsPerYear = 12;

    private readonly Lazy<MarketHistory> history = new(() => new MarketHistory(
        prices.GetMonths().ToList(),
        Instrument.All.Select(i => Describe(i, prices)).ToList()));

    public IReadOnlyList<Month> GetMonths() => history.Value.Months;

    public IReadOnlyList<InstrumentInfo> GetInstruments(string monthId)
    {
        var start = prices.RequireMonth(monthId).Start;
        return Instrument.All
            .Select(i => new InstrumentInfo(i.Id, i.Name, i.AssetClass, prices.PriceIn(Currency, i, start)))
            .ToList();
    }

    public MarketHistory GetHistory() => history.Value;

    private static InstrumentHistory Describe(Instrument instrument, IPriceSource prices)
    {
        // One more price than there are months, because the first month needs a start.
        var values = prices.ValuationDates.Select(date => prices.PriceIn(Currency, instrument, date)).ToList();

        return new InstrumentHistory(
            instrument.Id,
            instrument.Name,
            instrument.AssetClass,
            instrument.Currency,
            prices.IsInvented(instrument.Id),
            Math.Round(values[0], 4),
            values.Skip(1).Select(v => Math.Round(v, 4)).ToList(),
            values.Skip(1).Select((_, month) => ChangeInPercent(values, month + 1, 1)!.Value).ToList(),
            values.Skip(1).Select((_, month) => ChangeInPercent(values, month + 1, MonthsPerYear)).ToList());
    }

    private static decimal? ChangeInPercent(List<decimal> values, int end, int months) =>
        end < months ? null : Math.Round((values[end] / values[end - months] - 1) * 100, 4);
}
