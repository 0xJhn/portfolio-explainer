using System.Globalization;
using PortfolioExplainer.MarketData;

namespace PortfolioExplainer.Api;

/// <param name="Start">The last day of the month before, because that closing price is where the month starts.</param>
public record Month(string Id, DateOnly Start, DateOnly End);

public static class Months
{
    /// <summary>Months with a price at both ends, oldest first.</summary>
    public static IEnumerable<Month> GetMonths(this IPriceSource prices) =>
        prices.ValuationDates.Zip(
            prices.ValuationDates.Skip(1),
            (start, end) => new Month(end.ToString("yyyy-MM", CultureInfo.InvariantCulture), start, end));

    public static Month? FindMonth(this IPriceSource prices, string id) => prices.GetMonths().FirstOrDefault(m => m.Id == id);
}
