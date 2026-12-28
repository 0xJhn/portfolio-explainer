using PortfolioExplainer.Application.Clients;
using PortfolioExplainer.Application.Common;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Templates;

public class TemplateService(IPriceSource prices) : ITemplateService
{
    private const string AnyTemplate = "random";

    public IReadOnlyList<TemplateInfo> GetAll() =>
        PortfolioTemplate.All.Select(t => new TemplateInfo(t.Id, t.Name)).ToList();

    public ClientInput CreateDraft(string templateId, string monthId)
    {
        var template = FindTemplate(templateId)
            ?? throw new NotFoundException($"There is no type of investor called '{templateId}'.");
        var start = prices.RequireMonth(monthId).Start;

        return new ClientInput(
            SampleClients.RandomName(Random.Shared),
            template.PickHoldings(i => prices.PriceIn("EUR", i, start), Random.Shared).ToInput());
    }

    private static PortfolioTemplate? FindTemplate(string id) =>
        id == AnyTemplate
            ? PortfolioTemplate.All[Random.Shared.Next(PortfolioTemplate.All.Count)]
            : PortfolioTemplate.Find(id);
}
