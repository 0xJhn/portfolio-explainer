using System.Text.Json.Serialization;
using PortfolioExplainer.Analysis;
using PortfolioExplainer.Api;

var builder = WebApplication.CreateBuilder(args);

using var startupLogs = LoggerFactory.Create(logging => logging.AddConsole());
var prices = await PriceSetup.LoadAsync(
    builder.Configuration.GetSection("Prices").Get<PriceSettings>() ?? new PriceSettings(),
    DateTimeOffset.UtcNow,
    startupLogs.CreateLogger(nameof(PriceSetup)));

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton(prices.Source);
builder.Services.AddSingleton<AttributionCalculator>();
builder.Services.AddClients(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddExplanations(builder.Configuration);

var app = builder.Build();
await app.Services.PrepareClientsAsync();

var api = app.MapGroup("/api");
api.MapClients();
api.MapReports(prices.Origin);

app.Run();

public partial class Program;
