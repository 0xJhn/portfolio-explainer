using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PortfolioExplainer.Application.Clients;
using PortfolioExplainer.Application.Explanations;
using PortfolioExplainer.Application.Markets;
using PortfolioExplainer.Application.Reports;
using PortfolioExplainer.Application.Templates;
using PortfolioExplainer.Domain.Attribution;

namespace PortfolioExplainer.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddSingleton<IAttributionCalculator, AttributionCalculator>()
        .AddSingleton<IMarketService, MarketService>()
        .AddSingleton<ITemplateService, TemplateService>()
        .AddSingleton<IExplanationService>(s => new ExplanationService(
            s.GetRequiredService<IExplanationGenerator>(), s.GetRequiredService<ILogger<ExplanationService>>()))
        .AddScoped<IClientService, ClientService>()
        .AddScoped<IReportService, ReportService>();
}
