namespace PortfolioExplainer.Application.Clients;

public class ClientService(IPortfolioStore store) : IClientService
{
    public async Task<IReadOnlyList<ClientSummary>> GetAllAsync(CancellationToken cancellationToken) =>
        (await store.GetAllAsync(cancellationToken)).Select(p => new ClientSummary(p.ClientId, p.ClientName)).ToList();

    public async Task<ClientDetails> GetAsync(string clientId, CancellationToken cancellationToken) =>
        (await store.RequireAsync(clientId, cancellationToken)).ToDetails();

    public async Task<ClientDetails> AddAsync(ClientInput input, CancellationToken cancellationToken)
    {
        ClientValidator.ThrowIfInvalid(input);
        var portfolio = input.ToPortfolio(Guid.NewGuid().ToString("N"));
        await store.AddAsync(portfolio, cancellationToken);
        return portfolio.ToDetails();
    }

    public async Task<ClientDetails> UpdateAsync(string clientId, ClientInput input, CancellationToken cancellationToken)
    {
        ClientValidator.ThrowIfInvalid(input);
        var portfolio = input.ToPortfolio(clientId);
        return await store.UpdateAsync(portfolio, cancellationToken)
            ? portfolio.ToDetails()
            : throw PortfolioStoreExtensions.ClientNotFound();
    }

    public async Task DeleteAsync(string clientId, CancellationToken cancellationToken)
    {
        if (!await store.DeleteAsync(clientId, cancellationToken))
        {
            throw PortfolioStoreExtensions.ClientNotFound();
        }
    }
}
