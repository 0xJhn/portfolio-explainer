using Microsoft.EntityFrameworkCore;
using PortfolioExplainer.MarketData;
using PortfolioExplainer.Portfolio;

namespace PortfolioExplainer.Api;

public static class ClientSetup
{
    private const int RandomClients = 10;

    public static IServiceCollection AddClients(this IServiceCollection services, IConfiguration configuration, string folder)
    {
        var connection = configuration.GetConnectionString("Portfolios")
            ?? $"Data Source={Path.Combine(folder, "portfolios.db")}";

        return services
            .AddDbContext<PortfolioDbContext>(options => options.UseSqlite(connection))
            .AddScoped<IPortfolioStore, DatabasePortfolioStore>();
    }

    /// <summary>Adds sample clients to a new database only, so deleted clients stay deleted.</summary>
    public static async Task PrepareClientsAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        if (!await scope.ServiceProvider.GetRequiredService<PortfolioDbContext>().Database.EnsureCreatedAsync())
        {
            return;
        }

        var prices = scope.ServiceProvider.GetRequiredService<IPriceSource>();
        var store = scope.ServiceProvider.GetRequiredService<IPortfolioStore>();
        var date = prices.ValuationDates[^2];
        foreach (var client in SampleClients.Create(RandomClients, i => prices.PriceInEuros(i, date), seed: 1))
        {
            await store.AddAsync(client, CancellationToken.None);
        }
    }

    public static decimal PriceInEuros(this IPriceSource prices, Instrument instrument, DateOnly date) =>
        prices.GetPrice(instrument.Id, date) * prices.GetExchangeRate(instrument.Currency, "EUR", date);
}
