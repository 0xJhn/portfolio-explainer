using PortfolioExplainer.Application.Common;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Clients;

internal static class PortfolioStoreExtensions
{
    public static async Task<ClientPortfolio> RequireAsync(
        this IPortfolioStore store, string clientId, CancellationToken cancellationToken) =>
        await store.FindAsync(clientId, cancellationToken) ?? throw ClientNotFound();

    public static NotFoundException ClientNotFound() => new("This client does not exist. It may have been deleted.");
}
