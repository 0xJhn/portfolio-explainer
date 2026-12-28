namespace PortfolioExplainer.Infrastructure.Persistence;

public interface IDatabaseInitializer
{
    /// <summary>Creates the database when there is none yet, with sample clients in it.</summary>
    Task InitializeAsync(CancellationToken cancellationToken);
}
