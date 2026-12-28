namespace PortfolioExplainer.Domain.Portfolios;

/// <summary>A type of investor, used to fill a new portfolio with random holdings that suit them.</summary>
/// <param name="Mix">The share of each asset class. Together they are 1.</param>
public record PortfolioTemplate(string Id, string Name, IReadOnlyDictionary<AssetClass, decimal> Mix)
{
    private const int MaxInstrumentsPerClass = 3;

    public static IReadOnlyList<PortfolioTemplate> All { get; } =
    [
        new("careful", "Careful", Shares(stocks: 0.15m, bonds: 0.55m, crypto: 0m, cash: 0.30m)),
        new("balanced", "Balanced", Shares(stocks: 0.45m, bonds: 0.35m, crypto: 0.05m, cash: 0.15m)),
        new("growth", "Growth", Shares(stocks: 0.75m, bonds: 0.10m, crypto: 0.10m, cash: 0.05m)),
        new("crypto", "Crypto fan", Shares(stocks: 0.15m, bonds: 0m, crypto: 0.75m, cash: 0.10m)),
    ];

    public static PortfolioTemplate? Find(string id) => All.FirstOrDefault(t => t.Id == id);

    /// <summary>Picks random instruments and amounts that together are worth 50,000 to 500,000.</summary>
    /// <param name="price">What one unit of an instrument costs in the portfolio's currency.</param>
    public IReadOnlyList<Holding> PickHoldings(Func<Instrument, decimal> price, Random random)
    {
        var total = random.Next(50, 501) * 1_000m;
        var holdings = new List<Holding>();

        foreach (var (assetClass, share) in Mix.Where(m => m.Value > 0))
        {
            var choices = Instrument.All.Where(i => i.AssetClass == assetClass).ToArray();
            random.Shuffle(choices);
            var picked = choices.Take(random.Next(1, MaxInstrumentsPerClass + 1)).ToList();

            // Uneven amounts look more like a real portfolio.
            var weights = picked.Select(_ => random.Next(1, 5)).ToList();
            holdings.AddRange(picked.Zip(weights, (instrument, weight) =>
                new Holding(instrument, Units(instrument, total * share * weight / weights.Sum(), price(instrument)))));
        }

        return holdings;
    }

    /// <summary>Whole units, except for coins that cost more than most people would put into one.</summary>
    private static decimal Units(Instrument instrument, decimal amount, decimal price) =>
        instrument.AssetClass == AssetClass.Crypto && price >= 100
            ? Math.Max(0.001m, Math.Round(amount / price, 3))
            : Math.Max(1m, Math.Round(amount / price));

    private static Dictionary<AssetClass, decimal> Shares(decimal stocks, decimal bonds, decimal crypto, decimal cash) => new()
    {
        [AssetClass.Stock] = stocks,
        [AssetClass.Bond] = bonds,
        [AssetClass.Crypto] = crypto,
        [AssetClass.Cash] = cash,
    };
}
