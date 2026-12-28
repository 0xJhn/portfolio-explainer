using Microsoft.Extensions.Logging.Abstractions;
using PortfolioExplainer.Application.Explanations;
using PortfolioExplainer.Application.Explanations.Checks;
using PortfolioExplainer.Domain.Attribution;
using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;
using PortfolioExplainer.Infrastructure.MarketData.Sources;
using PortfolioExplainer.Tests.Support;

namespace PortfolioExplainer.Tests.Application;

public class ExplanationTests
{
    private static readonly AttributionReport Report = TestData.Report;

    [Fact]
    public async Task Template_text_passes_its_own_check_for_every_sample()
    {
        var prices = new SamplePriceSource(MonthEnds.Last(61, new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero)));
        var generator = new TemplateExplanationGenerator();

        foreach (var portfolio in SampleClients.Create(10, i => prices.GetPrice(i.Id, prices.ValuationDates[0]), seed: 1))
        {
            foreach (var (start, end) in prices.ValuationDates.Zip(prices.ValuationDates.Skip(1)))
            {
                var report = new AttributionCalculator(prices).Calculate(portfolio, start, end);
                var text = await generator.GenerateAsync(report, CancellationToken.None);

                Assert.Empty(FigureChecker.FindUnknownFigures(text, report));
                Assert.Empty(DirectionChecker.FindWrongDirections(text, report));
            }
        }
    }

    [Fact]
    public async Task Template_names_the_main_cause_and_the_main_offset()
    {
        var text = await new TemplateExplanationGenerator().GenerateAsync(Report, CancellationToken.None);

        Assert.StartsWith("The portfolio fell 4.2% in November 2026, a loss of EUR 6,188.", text);
        Assert.Contains("The largest contribution came from ASML, which lost 8.0%", text);
        Assert.Contains("Working the other way, Euro government bond fund gained 0.8%", text);
    }

    [Theory]
    [InlineData("The portfolio fell 4.2% in November 2026.")]
    [InlineData("The portfolio fell about 4%.")]
    [InlineData("ASML lost EUR 2,720.")]
    public void Accepts_calculated_figures(string text) =>
        Assert.Empty(FigureChecker.FindUnknownFigures(text, Report));

    [Theory]
    [InlineData("The portfolio fell 9.7%.", "9.7")]
    [InlineData("The portfolio fell 4.3%.", "4.3")]
    [InlineData("ASML lost EUR 123,456.", "123,456")]
    public void Flags_invented_figures(string text, string expected) =>
        Assert.Equal([expected], FigureChecker.FindUnknownFigures(text, Report));

    [Fact]
    public async Task Replaces_a_text_that_contains_an_invented_figure()
    {
        var result = await Explain(new Scripted("Bitcoin crashed 77%."));

        Assert.Equal("template", result.Source);
        Assert.Equal(FallbackReason.UnknownFigures, result.Fallback);
        Assert.Equal(["77"], result.RejectedFigures);
        Assert.DoesNotContain("77", result.Text);
    }

    [Fact]
    public async Task Replaces_a_text_that_moves_a_holding_the_wrong_way()
    {
        // The figure is right, so only the direction gives it away.
        var result = await Explain(new Scripted("The portfolio fell 4.2%. ASML rose 8.0%."));

        Assert.Equal("template", result.Source);
        Assert.Equal(FallbackReason.WrongDirection, result.Fallback);
        Assert.Empty(result.RejectedFigures);
        Assert.Contains("ASML, which lost 8.0%", result.Text);
    }

    [Fact]
    public async Task Keeps_a_text_whose_figures_are_all_calculated()
    {
        var result = await Explain(new Scripted("The portfolio fell 4.2%."));

        Assert.Equal("scripted", result.Source);
        Assert.Null(result.Fallback);
        Assert.Equal("The portfolio fell 4.2%.", result.Text);
    }

    [Theory]
    [InlineData(-1, -1, "Exchange rates cost EUR 483 of the total.")]
    [InlineData(-1, 1, "Exchange rates softened the loss by EUR 483.")]
    [InlineData(1, 1, "Exchange rates added EUR 483 of the total.")]
    [InlineData(1, -1, "Exchange rates reduced the gain by EUR 483.")]
    [InlineData(0, -1, "Exchange rates cost EUR 483.")]
    public async Task Says_whether_exchange_rates_helped_or_hurt(int totalSign, int currencySign, string expected)
    {
        var report = Report with
        {
            Change = totalSign * Math.Abs(Report.Change),
            Contributions = Report.Contributions
                .Select(c => c with { CurrencyEffect = currencySign * Math.Abs(c.CurrencyEffect) })
                .ToList(),
        };

        var text = await new TemplateExplanationGenerator().GenerateAsync(report, CancellationToken.None);

        Assert.EndsWith(expected, text);
    }

    [Fact]
    public async Task Uses_the_template_when_the_generator_fails()
    {
        var result = await Explain(new Broken());

        Assert.Equal("template", result.Source);
        Assert.Equal(FallbackReason.Unavailable, result.Fallback);
        Assert.StartsWith("The portfolio fell 4.2%", result.Text);
    }

    [Fact]
    public async Task Uses_the_template_when_the_generator_returns_nothing() =>
        Assert.Equal(FallbackReason.Unavailable, (await Explain(new Scripted(" "))).Fallback);

    [Fact]
    public async Task Stops_waiting_for_a_slow_generator()
    {
        var service = new ExplanationService(
            new Endless(), NullLogger<ExplanationService>.Instance, TimeSpan.FromMilliseconds(50));

        var result = await service.ExplainAsync(Report, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(FallbackReason.Unavailable, result.Fallback);
    }

    [Fact]
    public async Task Does_no_extra_work_when_the_reader_has_left()
    {
        var service = new ExplanationService(new Endless(), NullLogger<ExplanationService>.Instance);
        using var reader = new CancellationTokenSource(50);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ExplainAsync(Report, reader.Token));
    }

    private static Task<ExplanationResult> Explain(IExplanationGenerator generator) =>
        new ExplanationService(generator, NullLogger<ExplanationService>.Instance)
            .ExplainAsync(Report, CancellationToken.None);

    private class Broken : IExplanationGenerator
    {
        public string Source => "broken";

        public Task<string> GenerateAsync(AttributionReport report, CancellationToken cancellationToken) =>
            throw new HttpRequestException("No connection.");
    }

    private class Endless : IExplanationGenerator
    {
        public string Source => "endless";

        public async Task<string> GenerateAsync(AttributionReport report, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return "";
        }
    }

    private class Scripted(string text) : IExplanationGenerator
    {
        public string Source => "scripted";

        public Task<string> GenerateAsync(AttributionReport report, CancellationToken cancellationToken) =>
            Task.FromResult(text);
    }
}
