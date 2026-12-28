using PortfolioExplainer.Application.Common;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Application.Clients;

internal static class ClientValidator
{
    private const int MaxNameLength = 60;
    private const decimal MaxQuantity = 1_000_000_000m;

    public static void ThrowIfInvalid(ClientInput input)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > MaxNameLength)
        {
            errors["name"] = [$"Enter a name of at most {MaxNameLength} characters."];
        }

        if (FindHoldingsError(input.Holdings ?? []) is { } error)
        {
            errors["holdings"] = [error];
        }

        if (errors.Count > 0)
        {
            throw new InvalidInputException(errors);
        }
    }

    private static string? FindHoldingsError(IReadOnlyList<HoldingInput?> holdings)
    {
        if (holdings.Count == 0)
        {
            return "Add at least one holding.";
        }

        if (holdings.Any(h => h?.InstrumentId is null || Instrument.Find(h.InstrumentId) is null))
        {
            return "Choose an investment from the list for every holding.";
        }

        if (holdings.DistinctBy(h => h!.InstrumentId).Count() < holdings.Count)
        {
            return "Use every investment only once.";
        }

        return holdings.Any(h => h!.Quantity is <= 0 or > MaxQuantity)
            ? "Every amount must be more than 0 and at most 1 billion."
            : null;
    }
}
