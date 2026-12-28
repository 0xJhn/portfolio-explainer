using System.Reflection;
using PortfolioExplainer.Application.Clients;
using PortfolioExplainer.Domain.Portfolios;
using PortfolioExplainer.Infrastructure.Persistence;

namespace PortfolioExplainer.Tests;

/// <summary>Dependencies only point inwards: Api, Infrastructure, Application, Domain.</summary>
public class ArchitectureTests
{
    [Fact]
    public void Domain_depends_on_nothing_but_dotnet() =>
        Assert.All(
            typeof(ClientPortfolio).Assembly.GetReferencedAssemblies(),
            reference => Assert.StartsWith("System", reference.Name));

    [Fact]
    public void Application_only_knows_the_domain() =>
        Assert.Equal(["PortfolioExplainer.Domain"], OwnReferences(typeof(IClientService).Assembly));

    [Fact]
    public void Infrastructure_does_not_know_the_api() =>
        Assert.DoesNotContain("PortfolioExplainer.Api", OwnReferences(typeof(PortfolioDbContext).Assembly));

    private static IEnumerable<string> OwnReferences(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(r => r.Name!).Where(n => n.StartsWith("PortfolioExplainer"));
}
