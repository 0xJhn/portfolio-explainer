using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Tests.Domain;

public class PortfolioTemplateTests
{
    [Fact]
    public void Every_draw_is_a_valid_portfolio_that_follows_the_mix()
    {
        var random = new Random(1);
        foreach (var template in PortfolioTemplate.All)
        {
            Assert.Equal(1m, template.Mix.Values.Sum());
            for (var draw = 0; draw < 200; draw++)
            {
                var holdings = template.PickHoldings(Price, random);
                var total = holdings.Sum(Value);

                Assert.Equal(holdings.Count, holdings.DistinctBy(h => h.Instrument.Id).Count());
                Assert.All(holdings, h => Assert.True(h.Quantity > 0));
                Assert.InRange(total, 45_000m, 510_000m);
                foreach (var (assetClass, share) in template.Mix)
                {
                    var actual = holdings.Where(h => h.Instrument.AssetClass == assetClass).Sum(Value) / total;
                    Assert.InRange(actual, share - 0.03m, share + 0.03m);
                }
            }
        }
    }

    [Fact]
    public void Draws_differ()
    {
        var random = new Random(1);
        var draws = Enumerable.Range(0, 20).Select(_ => PortfolioTemplate.All[0].PickHoldings(Price, random).Sum(Value));

        Assert.True(draws.Distinct().Count() > 10);
    }

    [Fact]
    public void Sample_clients_are_the_same_every_time_and_have_unique_names()
    {
        var first = SampleClients.Create(10, Price, seed: 1);
        var second = SampleClients.Create(10, Price, seed: 1);

        Assert.Equal(12, first.Count);
        Assert.Equal(12, first.Select(c => c.ClientName).Distinct().Count());
        Assert.Equal(12, first.Select(c => c.ClientId).Distinct().Count());
        Assert.Equal(first.SelectMany(c => c.Holdings), second.SelectMany(c => c.Holdings));
    }

    private static decimal Value(Holding holding) => holding.Quantity * Price(holding.Instrument);

    private static decimal Price(Instrument instrument) => instrument.Id switch
    {
        "CASH-EUR" => 1m,
        "BTC" => 55_000m,
        "ETH" => 1_500m,
        "XRP" or "ADA" => 0.5m,
        _ => 100m,
    };
}
