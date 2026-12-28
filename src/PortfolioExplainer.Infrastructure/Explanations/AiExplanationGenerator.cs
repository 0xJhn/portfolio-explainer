using Microsoft.Extensions.AI;
using PortfolioExplainer.Application.Explanations;
using PortfolioExplainer.Domain.Attribution;

namespace PortfolioExplainer.Infrastructure.Explanations;

/// <summary>
/// Lets a language model put the calculated figures into words. Works with any <see cref="IChatClient"/>.
/// The model only sees finished figures, already sorted into what helped and what hurt, so it never has to
/// calculate or work out a direction. Small models get both wrong when they are left to do it themselves.
/// </summary>
public class AiExplanationGenerator(IChatClient client, string source) : IExplanationGenerator
{
    private const int MaxHoldingsPerSide = 3;

    private const string Instructions =
        """
        You explain to a private banker why a client's portfolio changed in value.
        Use only the facts you are given.

        - Write 3 to 5 plain sentences in one paragraph. No headings, lists or markdown.
        - Start with the overall result, then the first group of holdings, then the second group, then exchange rates.
        - Keep every holding in the group it is listed in, and do not comment on how the groups compare.
        - Call it "the portfolio", not "your portfolio".
        - Copy figures exactly as written. Never calculate, combine, round or estimate a figure.
        - Do not give reasons from outside the facts, such as news or market events.
        - Do not give advice or predictions.

        Example of the style, with made-up holdings:
        The portfolio rose 7.7% in March 2020, from EUR 71,000 to EUR 76,467, a gain of EUR 5,467. The largest part
        came from Alpha Shares, which rose 19.1% and added 6.9 percentage points to the return. Beta Coin rose 13.7% and
        added 1.7 percentage points. In the other direction, Gamma Bonds fell 5.3% and took 0.9 percentage points off
        the return. Exchange rates added EUR 377 of the total.
        """;

    public string Source => source;

    public async Task<string> GenerateAsync(AttributionReport report, CancellationToken cancellationToken)
    {
        var response = await client.GetResponseAsync(
            [new(ChatRole.System, Instructions), new(ChatRole.User, DescribeFacts(report))],
            new ChatOptions
            {
                Temperature = 0.2f,
                MaxOutputTokens = 400,
                // The facts are ready to use, so thinking first only makes the reader wait.
                Reasoning = new ReasoningOptions { Effort = ReasoningEffort.None },
            },
            cancellationToken);

        return response.Text.Trim();
    }

    private static string DescribeFacts(AttributionReport report)
    {
        var currency = report.BaseCurrency;
        var result = report.Change == 0
            ? "the portfolio's value did not change"
            : $"the portfolio {(report.Change < 0 ? "fell" : "rose")} {Wording.Percent(report.ReturnPercent)}, " +
              $"from {Wording.Money(report.StartValue, currency)} to {Wording.Money(report.EndValue, currency)}, " +
              $"{(report.Change < 0 ? "a loss" : "a gain")} of {Wording.Money(report.Change, currency)}";

        // Anything that would read as "0.0 percentage points" explains nothing.
        var relevant = report.Contributions.Where(c => Math.Abs(c.ContributionPoints) >= 0.05m).ToList();
        var down = DescribeGroup("pulled the portfolio down", relevant.Where(c => c.Change < 0));
        var up = DescribeGroup("pushed the portfolio up", relevant.Where(c => c.Change > 0));

        var currencyEffect = report.Contributions.Sum(c => c.CurrencyEffect);
        var exchangeRates = currencyEffect == 0
            ? "no effect"
            : Wording.CurrencyEffect(currencyEffect, report.Change, currency);

        return string.Join(
            "\n",
            $"Month: {Wording.Month(report.EndDate)}",
            $"Result: {result}",
            report.Change < 0 ? down : up,
            report.Change < 0 ? up : down,
            $"Exchange rates: {exchangeRates}");
    }

    private static string DescribeGroup(string effect, IEnumerable<HoldingContribution> holdings)
    {
        var lines = holdings
            .OrderByDescending(c => Math.Abs(c.Change))
            .Take(MaxHoldingsPerSide)
            .Select(c =>
                $"- {c.Name} {(c.Change < 0 ? "fell" : "rose")} {Wording.Percent(c.ReturnPercent)} and " +
                $"{(c.Change < 0 ? "took" : "added")} {Wording.Points(c.ContributionPoints)} " +
                $"{(c.Change < 0 ? "off" : "to")} the return")
            .ToList();

        return lines.Count == 0
            ? $"No holding {effect} by a noticeable amount."
            : $"Holdings that {effect}, largest effect first:\n{string.Join("\n", lines)}";
    }
}
