using System.Globalization;

namespace PortfolioExplainer.Application.Explanations;

/// <summary>
/// Writes figures the way every explanation shows them. They carry no sign, because the sentence says up or down.
/// </summary>
public static class Wording
{
    public static string Month(DateOnly date) => date.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    public static string Percent(decimal value) => $"{Number(value, 1)}%";

    public static string Points(decimal value) => $"{Number(value, 1)} percentage points";

    public static string Money(decimal value, string currency) => $"{currency} {Number(value, 0)}";

    /// <summary>What exchange rates did, to follow "Exchange rates". The effect must not be zero.</summary>
    public static string CurrencyEffect(decimal effect, decimal totalChange, string currency)
    {
        var amount = Money(effect, currency);
        return (effect < 0, Math.Sign(totalChange)) switch
        {
            (false, -1) => $"softened the loss by {amount}",
            (true, 1) => $"reduced the gain by {amount}",
            (true, _) => $"cost {amount}{(totalChange == 0 ? "" : " of the total")}",
            (false, _) => $"added {amount}{(totalChange == 0 ? "" : " of the total")}",
        };
    }

    private static string Number(decimal value, int decimals) =>
        Math.Round(Math.Abs(value), decimals, MidpointRounding.AwayFromZero)
            .ToString($"N{decimals}", CultureInfo.InvariantCulture);
}
