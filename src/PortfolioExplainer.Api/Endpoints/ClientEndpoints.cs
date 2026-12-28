using PortfolioExplainer.Application.Clients;

namespace PortfolioExplainer.Api.Endpoints;

public static class ClientEndpoints
{
    public static RouteGroupBuilder MapClients(this RouteGroupBuilder api)
    {
        var clients = api.MapGroup("/clients").WithTags("Clients");

        clients.MapGet("/", (IClientService service, CancellationToken cancellationToken) =>
                service.GetAllAsync(cancellationToken))
            .WithSummary("All clients, ordered by name");

        clients.MapGet("/{clientId}", (string clientId, IClientService service, CancellationToken cancellationToken) =>
                service.GetAsync(clientId, cancellationToken))
            .WithSummary("One client with their holdings")
            .ProducesProblem(StatusCodes.Status404NotFound);

        clients.MapPost("/", async (ClientInput input, IClientService service, CancellationToken cancellationToken) =>
            {
                var client = await service.AddAsync(input, cancellationToken);
                return TypedResults.Created($"/api/clients/{client.Id}", client);
            })
            .WithSummary("Adds a client")
            .ProducesValidationProblem();

        clients.MapPut("/{clientId}", (
                string clientId, ClientInput input, IClientService service, CancellationToken cancellationToken) =>
                service.UpdateAsync(clientId, input, cancellationToken))
            .WithSummary("Replaces a client's name and holdings")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        clients.MapDelete("/{clientId}", async (
                string clientId, IClientService service, CancellationToken cancellationToken) =>
            {
                await service.DeleteAsync(clientId, cancellationToken);
                return TypedResults.NoContent();
            })
            .WithSummary("Deletes a client")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }
}
