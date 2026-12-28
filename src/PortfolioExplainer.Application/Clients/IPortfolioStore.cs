using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Clients;

public interface IPortfolioStore
{
    /// <summary>All clients, ordered by name.</summary>
    Task<IReadOnlyList<ClientPortfolio>> GetAllAsync(CancellationToken cancellationToken);

    Task<ClientPortfolio?> FindAsync(string clientId, CancellationToken cancellationToken);

    Task AddAsync(ClientPortfolio portfolio, CancellationToken cancellationToken);

    /// <summary>Replaces the name and all holdings. Returns false when the client does not exist.</summary>
    Task<bool> UpdateAsync(ClientPortfolio portfolio, CancellationToken cancellationToken);

    /// <summary>Returns false when the client does not exist.</summary>
    Task<bool> DeleteAsync(string clientId, CancellationToken cancellationToken);
}
