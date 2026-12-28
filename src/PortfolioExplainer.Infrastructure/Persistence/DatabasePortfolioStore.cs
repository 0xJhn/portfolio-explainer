using Microsoft.EntityFrameworkCore;
using PortfolioExplainer.Application.Clients;
using PortfolioExplainer.Domain.Portfolios;
using PortfolioExplainer.Infrastructure.Persistence.Rows;

namespace PortfolioExplainer.Infrastructure.Persistence;

public class DatabasePortfolioStore(PortfolioDbContext database) : IPortfolioStore
{
    public async Task<IReadOnlyList<ClientPortfolio>> GetAllAsync(CancellationToken cancellationToken)
    {
        var rows = await database.Clients.AsNoTracking().Include(c => c.Holdings).ToListAsync(cancellationToken);
        return rows.Select(ToPortfolio).OrderBy(p => p.ClientName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<ClientPortfolio?> FindAsync(string clientId, CancellationToken cancellationToken) =>
        await Load(database.Clients.AsNoTracking(), clientId, cancellationToken) is { } row ? ToPortfolio(row) : null;

    public async Task AddAsync(ClientPortfolio portfolio, CancellationToken cancellationToken)
    {
        database.Clients.Add(new ClientRow
        {
            Id = portfolio.ClientId,
            Name = portfolio.ClientName,
            BaseCurrency = portfolio.BaseCurrency,
            Holdings = ToRows(portfolio),
        });
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(ClientPortfolio portfolio, CancellationToken cancellationToken)
    {
        if (await Load(database.Clients, portfolio.ClientId, cancellationToken) is not { } row)
        {
            return false;
        }

        row.Name = portfolio.ClientName;
        row.BaseCurrency = portfolio.BaseCurrency;

        var wanted = ToRows(portfolio).ToDictionary(h => h.InstrumentId);
        row.Holdings.RemoveAll(h => !wanted.ContainsKey(h.InstrumentId));
        foreach (var existing in row.Holdings)
        {
            wanted.Remove(existing.InstrumentId, out var changed);
            existing.Quantity = changed!.Quantity;
            existing.Position = changed.Position;
        }

        row.Holdings.AddRange(wanted.Values);
        await database.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(string clientId, CancellationToken cancellationToken) =>
        await database.Clients.Where(c => c.Id == clientId).ExecuteDeleteAsync(cancellationToken) > 0;

    private static Task<ClientRow?> Load(IQueryable<ClientRow> clients, string id, CancellationToken cancellationToken) =>
        clients.Include(c => c.Holdings).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    private static List<HoldingRow> ToRows(ClientPortfolio portfolio) =>
        portfolio.Holdings
            .Select((h, position) => new HoldingRow
            {
                ClientId = portfolio.ClientId,
                InstrumentId = h.Instrument.Id,
                Position = position,
                Quantity = h.Quantity,
            })
            .ToList();

    private static ClientPortfolio ToPortfolio(ClientRow row) => new(
        row.Id,
        row.Name,
        row.BaseCurrency,
        row.Holdings
            .OrderBy(h => h.Position)
            .Select(h => new Holding(
                Instrument.Find(h.InstrumentId)
                    ?? throw new InvalidOperationException($"Client {row.Id} holds unknown instrument {h.InstrumentId}."),
                h.Quantity))
            .ToList());
}
