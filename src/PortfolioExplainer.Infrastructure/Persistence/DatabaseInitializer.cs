using PortfolioExplainer.Application.Clients;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Infrastructure.Persistence;

public class DatabaseInitializer(PortfolioDbContext database, IPortfolioStore store, IPriceSource prices) : IDatabaseInitializer
{
    private const int RandomClients = 10;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        // Sample clients go into a new database only, so deleted clients stay deleted.
        if (!await database.Database.EnsureCreatedAsync(cancellationToken))
        {
            return;
        }

        var date = prices.ValuationDates[^2];
        foreach (var client in SampleClients.Create(RandomClients, i => prices.PriceIn("EUR", i, date), seed: 1))
        {
            await store.AddAsync(client, cancellationToken);
        }
    }
}
