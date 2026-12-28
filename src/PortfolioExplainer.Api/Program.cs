using System.Globalization;
using System.Text.Json.Serialization;
using PortfolioExplainer.Analysis;
using PortfolioExplainer.Api;
using PortfolioExplainer.Explanation;
using PortfolioExplainer.MarketData;
using PortfolioExplainer.Portfolio;

var builder = WebApplication.CreateBuilder(args);

using var startupLogs = LoggerFactory.Create(logging => logging.AddConsole());
var prices = await PriceSetup.LoadAsync(
    builder.Configuration.GetSection("Prices").Get<PriceSettings>() ?? new PriceSettings(),
    startupLogs.CreateLogger(nameof(PriceSetup)));

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IPortfolioStore, SamplePortfolioStore>();
builder.Services.AddSingleton(prices.Source);
builder.Services.AddSingleton<AttributionCalculator>();
builder.Services.AddExplanations(builder.Configuration);

var app = builder.Build();
var api = app.MapGroup("/api");

api.MapGet("/clients", (IPortfolioStore store) =>
    store.GetAll().Select(p => new ClientSummary(p.ClientId, p.ClientName)));

// Lets the page say which prices are real.
api.MapGet("/prices", () => new PriceInfo(prices.Origin));

// The first valuation date only serves as a starting point, so it has no report of its own.
api.MapGet("/months", (IPriceSource prices) =>
    prices.ValuationDates.Skip(1).Select(d => d.ToString("yyyy-MM", CultureInfo.InvariantCulture)));

api.MapGet("/clients/{clientId}/attribution", (
    string clientId, string month, IPortfolioStore store, IPriceSource prices, AttributionCalculator calculator) =>
    BuildReport(clientId, month, store, prices, calculator) is { } report
        ? Results.Ok(report)
        : Results.NotFound());

// Separate from the figures, so a slow AI model never holds them up.
api.MapGet("/clients/{clientId}/explanation", async (
    string clientId, string month, IPortfolioStore store, IPriceSource prices, AttributionCalculator calculator,
    ExplanationService explanations, CancellationToken cancellationToken) =>
    BuildReport(clientId, month, store, prices, calculator) is { } report
        ? Results.Ok(await explanations.ExplainAsync(report, cancellationToken))
        : Results.NotFound());

app.Run();

static AttributionReport? BuildReport(
    string clientId, string month, IPortfolioStore store, IPriceSource prices, AttributionCalculator calculator)
{
    var dates = prices.ValuationDates;
    var end = dates.Skip(1)
        .Cast<DateOnly?>()
        .FirstOrDefault(d => d!.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture) == month);

    return store.Find(clientId) is { } portfolio && end is { } endDate
        ? calculator.Calculate(portfolio, dates.Last(d => d < endDate), endDate)
        : null;
}

public record ClientSummary(string Id, string Name);

public record PriceInfo(PriceOrigin Origin);

public partial class Program;
