using System.Globalization;
using System.Text.RegularExpressions;
using PortfolioExplainer.Domain.Attribution;

namespace PortfolioExplainer.Application.Explanations.Checks;

/// <summary>
/// Finds figures in a text that do not appear in the calculated report.
/// It checks that a figure exists, not that it is attached to the right holding or direction.
/// </summary>
public static partial class FigureChecker
{
    public static IReadOnlyList<string> FindUnknownFigures(string text, AttributionReport report)
    {
        // "S&P 500" is a name, not a claim about the portfolio.
        foreach (var name in report.Contributions.Select(c => c.Name).OrderByDescending(n => n.Length))
        {
            text = text.Replace(name, " ", StringComparison.OrdinalIgnoreCase);
        }

        var known = KnownFigures(report).Select(Math.Abs).ToHashSet();
        return FigurePattern().Matches(text).Select(m => m.Value).Where(f => !IsKnown(f, known)).Distinct().ToList();
    }

    private static bool IsKnown(string figure, HashSet<decimal> known)
    {
        if (!decimal.TryParse(figure, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        // Compare at the precision the text uses, so 4.2 matches 4.1605.
        var point = figure.IndexOf('.');
        var decimals = Math.Min(point < 0 ? 0 : figure.Length - point - 1, 28);
        return known.Any(k => Math.Round(k, decimals, MidpointRounding.AwayFromZero) == value);
    }

    private static IEnumerable<decimal> KnownFigures(AttributionReport report)
    {
        decimal[] totals =
        [
            report.StartValue, report.EndValue, report.Change, report.ReturnPercent,
            report.Contributions.Sum(c => c.PriceEffect), report.Contributions.Sum(c => c.CurrencyEffect),
            report.StartDate.Day, report.StartDate.Year, report.EndDate.Day, report.EndDate.Year,
        ];

        return totals.Concat(report.Contributions.SelectMany(c => new[]
        {
            c.StartValue, c.EndValue, c.Change, c.ReturnPercent, c.ContributionPoints, c.PriceEffect, c.CurrencyEffect,
        }));
    }

    [GeneratedRegex(@"\d+(?:[.,]\d+)*")]
    private static partial Regex FigurePattern();
}
