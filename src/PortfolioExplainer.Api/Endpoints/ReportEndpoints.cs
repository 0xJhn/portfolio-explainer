using PortfolioExplainer.Application.Reports;

namespace PortfolioExplainer.Api.Endpoints;

public static class ReportEndpoints
{
    public static RouteGroupBuilder MapReports(this RouteGroupBuilder api)
    {
        var reports = api.MapGroup("").WithTags("Reports").ProducesProblem(StatusCodes.Status404NotFound);

        reports.MapGet("/overview", (string month, IReportService service, CancellationToken cancellationToken) =>
                service.GetOverviewAsync(month, cancellationToken))
            .WithSummary("All clients together, and the result of each");

        reports.MapGet("/clients/{clientId}/history", (
                string clientId, IReportService service, CancellationToken cancellationToken) =>
                service.GetHistoryAsync(clientId, cancellationToken))
            .WithSummary("A client's result in every month");

        reports.MapGet("/clients/{clientId}/attribution", (
                string clientId, string month, IReportService service, CancellationToken cancellationToken) =>
                service.GetAttributionAsync(clientId, month, cancellationToken))
            .WithSummary("What each holding contributed");

        // Separate from the figures, so a slow AI model never holds them up.
        reports.MapGet("/clients/{clientId}/explanation", (
                string clientId, string month, IReportService service, CancellationToken cancellationToken) =>
                service.GetExplanationAsync(clientId, month, cancellationToken))
            .WithSummary("The same figures in words");

        return api;
    }
}
