using Microsoft.EntityFrameworkCore;

namespace PortfolioExplainer.Portfolio;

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

internal class ClientRow
{
    public required string Id { get; init; }

    public required string Name { get; set; }

    public required string BaseCurrency { get; set; }

    public List<HoldingRow> Holdings { get; init; } = [];
}

internal class HoldingRow
{
    public required string ClientId { get; init; }

    public required string InstrumentId { get; init; }

    /// <summary>The order in which the holdings were entered.</summary>
    public int Position { get; set; }

    public decimal Quantity { get; set; }
}
