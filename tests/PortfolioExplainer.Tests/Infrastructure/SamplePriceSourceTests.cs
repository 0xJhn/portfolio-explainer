using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;
using PortfolioExplainer.Infrastructure.MarketData.Sources;

namespace PortfolioExplainer.Tests.Infrastructure;

public class SamplePriceSourceTests
{
    private static readonly IReadOnlyList<DateOnly> Dates = MonthEnds.Last(61, At("2026-12-28T12:00Z"));

    [Theory]
    [InlineData("2026-12-28T12:00Z", "2026-11-30")]
    [InlineData("2027-01-01T00:30Z", "2026-11-30")] // December's closing prices may not be out yet.
    [InlineData("2027-01-01T01:00Z", "2026-12-31")]
    [InlineData("2028-03-05T12:00Z", "2028-02-29")]
    public void Ends_at_the_last_completed_month(string now, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), MonthEnds.Last(3, At(now))[^1]);

    [Fact]
    public void Goes_back_month_by_month()
    {
        Assert.Equal(61, Dates.Count);
        Assert.Equal(new DateOnly(2021, 11, 30), Dates[0]);
        Assert.All(Dates.Zip(Dates.Skip(1)), pair => Assert.Equal(pair.First.AddDays(1).AddMonths(1).AddDays(-1), pair.Second));
    }

    [Fact]
    public void Every_instrument_has_a_believable_price_on_every_date()
    {
        var prices = new SamplePriceSource(Dates);

        foreach (var instrument in Instrument.All)
        {
            foreach (var (start, end) in Dates.Zip(Dates.Skip(1)))
            {
                var change = prices.GetPrice(instrument.Id, end) / prices.GetPrice(instrument.Id, start);
                Assert.InRange(change, 0.7m, 1.3m);
            }
        }

        Assert.All(Dates, d => Assert.InRange(prices.GetExchangeRate("USD", "EUR", d), 0.7m, 1.2m));
    }

    [Fact]
    public void Prices_do_not_depend_on_how_far_back_you_look() =>
        Assert.Equal(
            new SamplePriceSource(Dates).GetPrice("ASML", Dates[^1]),
            new SamplePriceSource([Dates[^1]]).GetPrice("ASML", Dates[^1]));

    private static DateTimeOffset At(string time) => DateTimeOffset.Parse(time);
}
