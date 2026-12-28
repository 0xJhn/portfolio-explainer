using PortfolioExplainer.Analysis;
using PortfolioExplainer.Explanation;
using PortfolioExplainer.MarketData;
using PortfolioExplainer.Portfolio;

namespace PortfolioExplainer.Tests;

public class ExplanationTests
{
    private static readonly AttributionReport Report = new AttributionCalculator(new SamplePriceSource())
        .Calculate(new SamplePortfolioStore().Find("de-vries")!, new DateOnly(2026, 10, 31), new DateOnly(2026, 11, 30));

    [Fact]
    public async Task Template_text_passes_its_own_check_for_every_sample()
    {
        var prices = new SamplePriceSource();
        var generator = new TemplateExplanationGenerator();

        foreach (var portfolio in new SamplePortfolioStore().GetAll())
        {
            foreach (var (start, end) in prices.ValuationDates.Zip(prices.ValuationDates.Skip(1)))
            {
                var report = new AttributionCalculator(prices).Calculate(portfolio, start, end);
                var text = await generator.GenerateAsync(report, CancellationToken.None);

                Assert.Empty(FigureChecker.FindUnknownFigures(text, report));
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
        var result = await new ExplanationService(new Scripted("Bitcoin crashed 77%."))
            .ExplainAsync(Report, CancellationToken.None);

        Assert.Equal("template", result.Source);
        Assert.Equal(["77"], result.RejectedFigures);
        Assert.DoesNotContain("77", result.Text);
    }

    [Fact]
    public async Task Keeps_a_text_whose_figures_are_all_calculated()
    {
        var result = await new ExplanationService(new Scripted("The portfolio fell 4.2%."))
            .ExplainAsync(Report, CancellationToken.None);

        Assert.Equal("scripted", result.Source);
        Assert.Equal("The portfolio fell 4.2%.", result.Text);
    }

    private class Scripted(string text) : IExplanationGenerator
    {
        public string Source => "scripted";

        public Task<string> GenerateAsync(AttributionReport report, CancellationToken cancellationToken) =>
            Task.FromResult(text);
    }
}
