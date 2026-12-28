using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OllamaSharp;
using PortfolioExplainer.Application.Clients;
using PortfolioExplainer.Application.Explanations;
using PortfolioExplainer.Application.Markets;
using PortfolioExplainer.Infrastructure.Explanations;
using PortfolioExplainer.Infrastructure.MarketData;
using PortfolioExplainer.Infrastructure.Persistence;

namespace PortfolioExplainer.Infrastructure;

/// <summary>The only place that picks implementations, based on the configuration.</summary>
public static class DependencyInjection
{
    /// <param name="folder">Where the database file goes when no connection string is set.</param>
    public static async Task<IServiceCollection> AddInfrastructureAsync(
        this IServiceCollection services, IConfiguration configuration, string folder, ILogger logger)
    {
        var prices = await PriceLoader.LoadAsync(
            configuration.GetSection("Prices").Get<PriceSettings>() ?? new PriceSettings(), DateTimeOffset.UtcNow, logger);

        return services
            .AddSingleton(prices.Source)
            .AddSingleton(new PriceInfo(prices.Origin))
            .AddSingleton(CreateGenerator(configuration.GetSection("Ai").Get<AiSettings>() ?? new AiSettings()))
            .AddDbContext<PortfolioDbContext>(options => options.UseSqlite(
                configuration.GetConnectionString("Portfolios") ?? $"Data Source={Path.Combine(folder, "portfolios.db")}"))
            .AddScoped<IPortfolioStore, DatabasePortfolioStore>()
            .AddScoped<IDatabaseInitializer, DatabaseInitializer>();
    }

    private static IExplanationGenerator CreateGenerator(AiSettings settings) => settings.Provider.ToLowerInvariant() switch
    {
        "template" => new TemplateExplanationGenerator(),
        "ollama" => new AiExplanationGenerator(new OllamaApiClient(settings.Endpoint, settings.Model), settings.Model),
        _ => throw new InvalidOperationException($"Unknown Ai:Provider '{settings.Provider}'. Use Template or Ollama."),
    };
}
