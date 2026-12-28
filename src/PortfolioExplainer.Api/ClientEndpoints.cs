using PortfolioExplainer.MarketData;
using PortfolioExplainer.Portfolio;

namespace PortfolioExplainer.Api;

public record ClientSummary(string Id, string Name);

public record HoldingInput(string? InstrumentId, decimal Quantity);

public record ClientInput(string? Name, IReadOnlyList<HoldingInput?>? Holdings);

public record ClientDetails(string Id, string Name, IEnumerable<HoldingInput> Holdings);

/// <param name="StartPrice">What one unit cost in euros at the start of the month.</param>
public record InstrumentInfo(string Id, string Name, AssetClass AssetClass, decimal StartPrice);

public record TemplateInfo(string Id, string Name);

public static class ClientEndpoints
{
    private const int MaxNameLength = 60;
    private const decimal MaxQuantity = 1_000_000_000m;

    public static void MapClients(this RouteGroupBuilder api)
    {
        api.MapGet("/clients", async (IPortfolioStore store, CancellationToken cancellationToken) =>
            (await store.GetAllAsync(cancellationToken)).Select(p => new ClientSummary(p.ClientId, p.ClientName)));

        api.MapGet("/clients/{clientId}", async (
            string clientId, IPortfolioStore store, CancellationToken cancellationToken) =>
            await store.FindAsync(clientId, cancellationToken) is { } portfolio
                ? Results.Ok(ToDetails(portfolio))
                : Results.NotFound());

        api.MapPost("/clients", async (ClientInput input, IPortfolioStore store, CancellationToken cancellationToken) =>
        {
            if (Validate(input) is { Count: > 0 } errors)
            {
                return Results.ValidationProblem(errors);
            }

            var portfolio = ToPortfolio(Guid.NewGuid().ToString("N"), input);
            await store.AddAsync(portfolio, cancellationToken);
            return Results.Created($"/api/clients/{portfolio.ClientId}", ToDetails(portfolio));
        });

        api.MapPut("/clients/{clientId}", async (
            string clientId, ClientInput input, IPortfolioStore store, CancellationToken cancellationToken) =>
        {
            if (Validate(input) is { Count: > 0 } errors)
            {
                return Results.ValidationProblem(errors);
            }

            var portfolio = ToPortfolio(clientId, input);
            return await store.UpdateAsync(portfolio, cancellationToken)
                ? Results.Ok(ToDetails(portfolio))
                : Results.NotFound();
        });

        api.MapDelete("/clients/{clientId}", async (
            string clientId, IPortfolioStore store, CancellationToken cancellationToken) =>
            await store.DeleteAsync(clientId, cancellationToken) ? Results.NoContent() : Results.NotFound());

        api.MapGet("/instruments", (string month, IPriceSource prices) =>
            prices.FindMonth(month) is { } found
                ? Results.Ok(Instrument.All.Select(i =>
                    new InstrumentInfo(i.Id, i.Name, i.AssetClass, prices.PriceInEuros(i, found.Start))))
                : Results.NotFound());

        api.MapGet("/templates", () => PortfolioTemplate.All.Select(t => new TemplateInfo(t.Id, t.Name)));

        // Only a proposal, nothing is saved. The template id "random" draws a template too.
        api.MapGet("/templates/{templateId}/draft", (string templateId, string month, IPriceSource prices) =>
            FindTemplate(templateId) is { } template && prices.FindMonth(month) is { } found
                ? Results.Ok(new ClientInput(
                    SampleClients.RandomName(Random.Shared),
                    ToInput(template.PickHoldings(i => prices.PriceInEuros(i, found.Start), Random.Shared))))
                : Results.NotFound());
    }

    private static PortfolioTemplate? FindTemplate(string id) =>
        id == "random"
            ? PortfolioTemplate.All[Random.Shared.Next(PortfolioTemplate.All.Count)]
            : PortfolioTemplate.Find(id);

    private static Dictionary<string, string[]> Validate(ClientInput input)
    {
        var errors = new Dictionary<string, string[]>();
        var holdings = input.Holdings ?? [];

        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > MaxNameLength)
        {
            errors["name"] = [$"Enter a name of at most {MaxNameLength} characters."];
        }

        if (holdings.Count == 0)
        {
            errors["holdings"] = ["Add at least one holding."];
        }
        else if (holdings.Any(h => h?.InstrumentId is null || Instrument.Find(h.InstrumentId) is null))
        {
            errors["holdings"] = ["Choose an investment from the list for every holding."];
        }
        else if (holdings.DistinctBy(h => h!.InstrumentId).Count() < holdings.Count)
        {
            errors["holdings"] = ["Use every investment only once."];
        }
        else if (holdings.Any(h => h!.Quantity is <= 0 or > MaxQuantity))
        {
            errors["holdings"] = ["Every amount must be more than 0 and at most 1 billion."];
        }

        return errors;
    }

    private static ClientPortfolio ToPortfolio(string id, ClientInput valid) => new(
        id,
        valid.Name!.Trim(),
        "EUR",
        valid.Holdings!.Select(h => new Holding(Instrument.Find(h!.InstrumentId!)!, h.Quantity)).ToList());

    private static ClientDetails ToDetails(ClientPortfolio portfolio) =>
        new(portfolio.ClientId, portfolio.ClientName, ToInput(portfolio.Holdings));

    private static List<HoldingInput> ToInput(IEnumerable<Holding> holdings) =>
        holdings.Select(h => new HoldingInput(h.Instrument.Id, h.Quantity)).ToList();
}
