using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using PortfolioExplainer.Tests.Support;

namespace PortfolioExplainer.Tests.Api;

public sealed class ErrorTests : IDisposable
{
    private readonly ApiFactory api = new();

    public void Dispose() => api.Dispose();

    [Theory]
    [InlineData("GET", "/api/nothing-here", null, HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/overview", null, HttpStatusCode.BadRequest)]
    [InlineData("POST", "/api/clients", "not json", HttpStatusCode.BadRequest)]
    [InlineData("POST", "/api/clients", """{"name":"A","holdings":[{"instrumentId":"ASML","quantity":"many"}]}""", HttpStatusCode.BadRequest)]
    [InlineData("DELETE", "/api/months", null, HttpStatusCode.MethodNotAllowed)]
    public async Task Every_error_is_problem_details_without_internals(
        string method, string url, string? body, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = body is null ? null : new StringContent(body, Encoding.UTF8, "application/json"),
        };

        var response = await api.Client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal((int)expected, JsonDocument.Parse(text).RootElement.GetProperty("status").GetInt32());
        Assert.DoesNotContain("Exception", text);
    }

    [Fact]
    public async Task Describes_every_endpoint()
    {
        var document = await api.Client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.Equal(
            ["/api/clients", "/api/clients/{clientId}", "/api/clients/{clientId}/attribution", "/api/clients/{clientId}/explanation",
                "/api/clients/{clientId}/history", "/api/instruments", "/api/market", "/api/months", "/api/overview", "/api/prices",
                "/api/templates", "/api/templates/{templateId}/draft"],
            document.GetProperty("paths").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }
}
