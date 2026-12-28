using PortfolioExplainer.Application.Explanations;
using PortfolioExplainer.Application.Explanations.Checks;
using PortfolioExplainer.Domain.Attribution;
using PortfolioExplainer.Tests.Support;

namespace PortfolioExplainer.Tests.Application;

/// <summary>In the report, everything fell except the bond fund, cash did not move and exchange rates cost money.</summary>
public class DirectionCheckerTests
{
    private static readonly AttributionReport Report = TestData.Report;

    [Theory]
    [InlineData("The portfolio fell 4.2%, from EUR 148,720 to EUR 142,533, a loss of EUR 6,188.")]
    [InlineData("The largest part came from ASML, which fell 8.0% and took 1.8 percentage points off the return.")]
    [InlineData("Bitcoin fell 11.0%, while the Euro government bond fund rose 0.8% and added 0.2 percentage points to the portfolio's return.")]
    [InlineData("ASML fell 8.0%, whereas a rise of 0.8% came from the Euro government bond fund.")]
    [InlineData("Ethereum also contributed to the loss by falling 15.3%.")]
    [InlineData("The Euro government bond fund rose 0.8%, but this did not make up for the loss.")]
    [InlineData("Exchange rates cost EUR 483 of the total.")]
    [InlineData("No holding pushed the portfolio up by a noticeable amount.")]
    [InlineData("Cash did not change.")]
    [InlineData("")]
    public void Accepts_the_right_direction(string text) =>
        Assert.Empty(DirectionChecker.FindWrongDirections(text, Report));

    [Theory]
    [InlineData("The portfolio rose 4.2%.", "portfolio")]
    [InlineData("The portfolio changed by 4.2%, a gain of EUR 6,188.", "portfolio")]
    [InlineData("Bitcoin rose 11.0%.", "Bitcoin")]
    [InlineData("Bitcoin was up 11.0%.", "Bitcoin")]
    [InlineData("Bitcoin's 11.0% increase stood out.", "Bitcoin")]
    [InlineData("Bitcoin fell 11.0% and added 1.3 percentage points to the return.", "Bitcoin")]
    [InlineData("ASML fell 8.0%, while bitcoin gained 11.0%.", "bitcoin")]
    [InlineData("The Euro government bond fund fell 0.8%.", "Euro government bond fund")]
    [InlineData("The Euro government bond fund took 0.2 percentage points off the return.", "Euro government bond fund")]
    [InlineData("Cash rose.", "Cash")]
    [InlineData("Exchange rates added EUR 483 of the total.", "exchange rates")]
    [InlineData("Exchange rates softened the loss by EUR 483.", "exchange rates")]
    public void Finds_the_wrong_direction(string text, string expected) =>
        Assert.Equal([expected], DirectionChecker.FindWrongDirections(text, Report));

    [Theory]
    [InlineData("Exchange rates softened the loss by EUR 483.", true)]
    [InlineData("Exchange rates reduced the loss by EUR 483.", true)]
    [InlineData("Exchange rates reduced the gain by EUR 483.", false)]
    [InlineData("Exchange rates cost EUR 483.", false)]
    public void Knows_that_reducing_a_loss_helps(string text, bool accepted)
    {
        var helped = Report with
        {
            Contributions = Report.Contributions.Select(c => c with { CurrencyEffect = -c.CurrencyEffect }).ToList(),
        };

        Assert.Equal(accepted, DirectionChecker.FindWrongDirections(text, helped).Count == 0);
    }
}
