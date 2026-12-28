using System.Globalization;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Domain.Markets;

public static class PriceSourceExtensions
{
    /// <summary>Months with a price at both ends, oldest first.</summary>
    public static IEnumerable<Month> GetMonths(this IPriceSource prices) =>
        prices.ValuationDates.Zip(
            prices.ValuationDates.Skip(1),
            (start, end) => new Month(end.ToString("yyyy-MM", CultureInfo.InvariantCulture), start, end));

    public static Month? FindMonth(this IPriceSource prices, string id) => prices.GetMonths().FirstOrDefault(m => m.Id == id);

    public static decimal PriceIn(this IPriceSource prices, string currency, Instrument instrument, DateOnly date) =>
        prices.GetPrice(instrument.Id, date) * prices.GetExchangeRate(instrument.Currency, currency, date);

    public static decimal ValueOf(this IPriceSource prices, ClientPortfolio portfolio, DateOnly date) =>
        portfolio.Holdings.Sum(h => h.Quantity * prices.PriceIn(portfolio.BaseCurrency, h.Instrument, date));
}
