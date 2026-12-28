using System.Text.Json.Serialization;
using PortfolioExplainer.Api.Endpoints;
using PortfolioExplainer.Api.Errors;
using PortfolioExplainer.Application;
using PortfolioExplainer.Infrastructure;
using PortfolioExplainer.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

using (var startupLogs = LoggerFactory.Create(logging => logging.AddConsole()))
{
    await builder.Services.AddInfrastructureAsync(
        builder.Configuration, builder.Environment.ContentRootPath, startupLogs.CreateLogger("Startup"));
}

builder.Services
    .AddApplication()
    .AddOpenApi()
    .AddProblemDetails()
    .AddExceptionHandler<ApiExceptionHandler>()
    .ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapGroup("/api")
    .MapClients()
    .MapTemplates()
    .MapMarket()
    .MapReports();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(CancellationToken.None);
}

app.Run();

public partial class Program;
