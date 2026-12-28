using PortfolioExplainer.Application.Templates;

namespace PortfolioExplainer.Api.Endpoints;

public static class TemplateEndpoints
{
    public static RouteGroupBuilder MapTemplates(this RouteGroupBuilder api)
    {
        var templates = api.MapGroup("/templates").WithTags("Templates");

        templates.MapGet("/", (ITemplateService service) => service.GetAll())
            .WithSummary("Types of investor");

        templates.MapGet("/{templateId}/draft", (string templateId, string month, ITemplateService service) =>
                service.CreateDraft(templateId, month))
            .WithSummary("A random client that suits a type of investor, not saved")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }
}
