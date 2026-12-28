using Microsoft.Extensions.AI;
using PortfolioExplainer.Application.Explanations;
using PortfolioExplainer.Application.Explanations.Checks;
using PortfolioExplainer.Domain.Attribution;
using PortfolioExplainer.Infrastructure.Explanations;
using PortfolioExplainer.Tests.Support;

namespace PortfolioExplainer.Tests.Infrastructure;

public class AiExplanationGeneratorTests
{
    private static readonly AttributionReport Report = TestData.Report;

    [Fact]
    public async Task Gives_the_model_calculated_figures_sorted_by_direction()
    {
        var client = new FakeChatClient("Text.");

        await new AiExplanationGenerator(client, "model").GenerateAsync(Report, CancellationToken.None);

        var facts = client.Messages.Single(m => m.Role == ChatRole.User).Text;
        Assert.Empty(FigureChecker.FindUnknownFigures(facts, Report));
        Assert.Equal(
            """
            Month: November 2026
            Result: the portfolio fell 4.2%, from EUR 148,720 to EUR 142,533, a loss of EUR 6,188
            Holdings that pulled the portfolio down, largest effect first:
            - ASML fell 8.0% and took 1.8 percentage points off the return
            - Bitcoin fell 11.0% and took 1.3 percentage points off the return
            - Ethereum fell 15.3% and took 0.6 percentage points off the return
            Holdings that pushed the portfolio up, largest effect first:
            - Euro government bond fund rose 0.8% and added 0.2 percentage points to the return
            Exchange rates: cost EUR 483 of the total
            """,
            facts,
            ignoreLineEndingDifferences: true);
    }

    [Fact]
    public async Task Does_not_send_the_client_name() // The model does not need to know who the client is.
    {
        var client = new FakeChatClient("Text.");

        await new AiExplanationGenerator(client, "model").GenerateAsync(Report, CancellationToken.None);

        Assert.DoesNotContain(client.Messages, m => m.Text.Contains(Report.ClientName) || m.Text.Contains(Report.ClientId));
    }

    [Fact]
    public async Task Returns_the_trimmed_text_and_names_the_model()
    {
        var generator = new AiExplanationGenerator(new FakeChatClient("  The portfolio fell 4.2%.\n"), "model");

        Assert.Equal("The portfolio fell 4.2%.", await generator.GenerateAsync(Report, CancellationToken.None));
        Assert.Equal("model", generator.Source);
    }

    private sealed class FakeChatClient(string reply) : IChatClient
    {
        public IReadOnlyList<ChatMessage> Messages { get; private set; } = [];

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            Messages = messages.ToList();
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, reply)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
