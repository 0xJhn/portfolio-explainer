namespace PortfolioExplainer.Domain.Portfolios;

/// <summary>Fictional clients.</summary>
public static class SampleClients
{
    private static readonly string[] FirstNames =
        ["Anna", "Bram", "Chloe", "Daan", "Emma", "Finn", "Hassan", "Iris", "Jesse", "Lotte", "Mila", "Noah", "Sofia", "Yara"];

    private static readonly string[] LastNames =
        ["Bos", "Dekker", "de Graaf", "Hendriks", "Jansen", "Kaya", "Mulder", "Peters", "Smit", "van Dijk", "Visser", "Yilmaz"];

    public static string RandomName(Random random) =>
        $"{FirstNames[random.Next(FirstNames.Length)]} {LastNames[random.Next(LastNames.Length)]}";

    /// <summary>Two fixed clients and a number of random ones. The same seed gives the same clients.</summary>
    public static IReadOnlyList<ClientPortfolio> Create(int randomClients, Func<Instrument, decimal> price, int seed)
    {
        var random = new Random(seed);
        var clients = new List<ClientPortfolio>
        {
            Client("de-vries", "Family De Vries",
                ("ASML", 40m), ("MSFT", 50m), ("BTC", 0.2m), ("ETH", 2m), ("EUGOV", 600m), ("CASH-EUR", 40_000m)),
            Client("bakker", "J. Bakker",
                ("ASML", 10m), ("BTC", 0.02m), ("EUGOV", 1_800m), ("CASH-EUR", 15_000m)),
        };

        while (clients.Count < randomClients + 2)
        {
            var name = RandomName(random);
            if (clients.All(c => c.ClientName != name))
            {
                var template = PortfolioTemplate.All[clients.Count % PortfolioTemplate.All.Count];
                clients.Add(new ClientPortfolio(
                    $"sample-{clients.Count - 1}", name, "EUR", template.PickHoldings(price, random)));
            }
        }

        return clients;
    }

    private static ClientPortfolio Client(string id, string name, params (string InstrumentId, decimal Quantity)[] holdings) =>
        new(id, name, "EUR", holdings.Select(h => new Holding(Instrument.Find(h.InstrumentId)!, h.Quantity)).ToList());
}
