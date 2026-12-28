using System.Globalization;

namespace PortfolioExplainer.Explanation;

/// <summary>
/// Writes figures the way every explanation shows them. They carry no sign, because the sentence says up or down.
/// </summary>
internal static class Wording
{
    public static string Month(DateOnly date) => date.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    public static string Percent(decimal value) => $"{Number(value, 1)}%";

    public static string Points(decimal value) => $"{Number(value, 1)} percentage points";

    public static string Money(decimal value, string currency) => $"{currency} {Number(value, 0)}";

    private static string Number(decimal value, int decimals) =>
        Math.Round(Math.Abs(value), decimals, MidpointRounding.AwayFromZero)
            .ToString($"N{decimals}", CultureInfo.InvariantCulture);
}
