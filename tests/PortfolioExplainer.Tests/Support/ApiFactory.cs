using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PortfolioExplainer.Tests.Support;

/// <summary>Runs the API with sample prices and its own database, so tests need no network and never meet each other.</summary>
public sealed class ApiFactory : IDisposable
{
    private readonly string database = Path.Combine(Path.GetTempPath(), $"portfolio-test-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> factory;

    public ApiFactory()
    {
        factory = Start();
        Client = factory.CreateClient();
    }

    public HttpClient Client { get; }

    /// <summary>Another run of the API on the same database.</summary>
    public WebApplicationFactory<Program> Start() => new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
        .UseSetting("Prices:Provider", "Sample")
        .UseSetting("ConnectionStrings:Portfolios", $"Data Source={database};Pooling=False"));

    public void Dispose()
    {
        factory.Dispose();
        File.Delete(database);
    }
}
