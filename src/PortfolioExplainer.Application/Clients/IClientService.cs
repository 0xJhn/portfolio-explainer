namespace PortfolioExplainer.Application.Clients;

/// <summary>Reads and changes clients. Throws when a client does not exist or the input is not valid.</summary>
public interface IClientService
{
    Task<IReadOnlyList<ClientSummary>> GetAllAsync(CancellationToken cancellationToken);

    Task<ClientDetails> GetAsync(string clientId, CancellationToken cancellationToken);

    Task<ClientDetails> AddAsync(ClientInput input, CancellationToken cancellationToken);

    /// <summary>Replaces the name and all holdings.</summary>
    Task<ClientDetails> UpdateAsync(string clientId, ClientInput input, CancellationToken cancellationToken);

    Task DeleteAsync(string clientId, CancellationToken cancellationToken);
}
