namespace PortfolioExplainer.Domain.Markets;

public interface IPriceSource
{
    /// <summary>Dates that have a full set of prices, oldest first.</summary>
    IReadOnlyList<DateOnly> ValuationDates { get; }

    /// <summary>Price of one unit, in the instrument's own currency.</summary>
    decimal GetPrice(string instrumentId, DateOnly date);

    /// <summary>How much one unit of <paramref name="from"/> is worth in <paramref name="to"/>.</summary>
    decimal GetExchangeRate(string from, string to, DateOnly date);

    /// <summary>Whether the prices are made up, so the page never passes them off as real quotes.</summary>
    bool IsInvented(string instrumentId);
}
