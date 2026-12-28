using PortfolioExplainer.Application.Clients;

namespace PortfolioExplainer.Application.Templates;

public interface ITemplateService
{
    IReadOnlyList<TemplateInfo> GetAll();

    /// <summary>A random client that suits a type of investor. Only a proposal, nothing is saved.</summary>
    /// <param name="templateId">Use "random" to draw the type of investor too.</param>
    ClientInput CreateDraft(string templateId, string monthId);
}
