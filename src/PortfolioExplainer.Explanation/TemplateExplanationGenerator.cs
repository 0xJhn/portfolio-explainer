using System.Globalization;
using PortfolioExplainer.Analysis;

namespace PortfolioExplainer.Explanation;

/// <summary>Fixed sentences filled with calculated figures. Stands in for an AI model and is the fallback for one.</summary>
public class TemplateExplanationGenerator : IExplanationGenerator
{
    public string Source => "template";

    public Task<string> GenerateAsync(AttributionReport report, CancellationToken cancellationToken) =>
        Task.FromResult(Write(report));

    private static string Write(AttributionReport report)
    {
        var month = report.EndDate.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        var sentences = new List<string>
        {
            report.Change == 0
                ? $"The portfolio's value did not change in {month}."
                : $"The portfolio {(report.Change < 0 ? "fell" : "rose")} {Percent(report.ReturnPercent)} in {month}, " +
                  $"{(report.Change < 0 ? "a loss" : "a gain")} of {Money(report.Change, report.BaseCurrency)}.",
        };

        var losers = report.Contributions.Where(c => c.Change < 0).ToList();
        var winners = report.Contributions.Where(c => c.Change > 0).Reverse().ToList();
        var (drivers, offsets) = report.Change < 0 ? (losers, winners) : (winners, losers);

        if (drivers.Count > 0)
        {
            sentences.Add($"The largest contribution came from {drivers[0].Name}, which {Effect(drivers[0])}.");
        }

        if (drivers.Count > 1)
        {
            sentences.Add($"Next was {drivers[1].Name}, which {Effect(drivers[1])}.");
        }

        if (offsets.Count > 0)
        {
            sentences.Add($"Working the other way, {offsets[0].Name} {Effect(offsets[0])}.");
        }

        var currencyEffect = report.Contributions.Sum(c => c.CurrencyEffect);
        if (currencyEffect != 0)
        {
            sentences.Add(
                $"Exchange rates {(currencyEffect < 0 ? "cost" : "added")} {Money(currencyEffect, report.BaseCurrency)} of the total.");
        }

        return string.Join(" ", sentences);
    }

    private static string Effect(HoldingContribution c) =>
        $"{(c.Change < 0 ? "lost" : "gained")} {Percent(c.ReturnPercent)} and " +
        $"{(c.Change < 0 ? "took" : "added")} {Number(c.ContributionPoints, 1)} percentage points " +
        $"{(c.Change < 0 ? "off" : "to")} the portfolio's return";

    private static string Percent(decimal value) => $"{Number(value, 1)}%";

    private static string Money(decimal value, string currency) => $"{currency} {Number(value, 0)}";

    // The sentence already says up or down, so figures are written without a sign.
    private static string Number(decimal value, int decimals) =>
        Math.Round(Math.Abs(value), decimals, MidpointRounding.AwayFromZero)
            .ToString($"N{decimals}", CultureInfo.InvariantCulture);
}
