using Microsoft.EntityFrameworkCore;
using PortfolioExplainer.Domain.Portfolios;
using PortfolioExplainer.Infrastructure.Persistence.Rows;

namespace PortfolioExplainer.Infrastructure.Persistence;

/// <summary>How portfolios are stored. Only instrument ids are saved, because the details live in <see cref="Instrument"/>.</summary>
public class PortfolioDbContext(DbContextOptions<PortfolioDbContext> options) : DbContext(options)
{
    internal DbSet<ClientRow> Clients => Set<ClientRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<ClientRow>().HasKey(c => c.Id);
        model.Entity<ClientRow>().HasMany(c => c.Holdings).WithOne().HasForeignKey(h => h.ClientId);
        model.Entity<HoldingRow>().HasKey(h => new { h.ClientId, h.InstrumentId });
    }
}
