using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PortfolioExplainer.Domain.Markets;

namespace PortfolioExplainer.Infrastructure.MarketData.Sources;

/// <summary>
/// Invented month-end prices. They are not real quotes.
/// Every price follows from the instrument and the month alone, so it stays the same between runs.
/// </summary>
public class SamplePriceSource(IReadOnlyList<DateOnly> valuationDates) : IPriceSource
{
    private static readonly DateOnly FirstMonth = new(2020, 1, 1);

    /// <param name="Start">The price at the end of the first month.</param>
    /// <param name="Trend">The average change per month, where 0.01 is 1%.</param>
    /// <param name="Swing">How far a month can move away from the trend.</param>
    private record Series(decimal Start, decimal Trend, decimal Swing);

    private static readonly Dictionary<string, Series> Prices = new()
    {
        ["ASML"] = new(300m, 0.014m, 0.11m),
        ["SHELL"] = new(24m, 0.005m, 0.08m),
        ["HEINEKEN"] = new(90m, 0.001m, 0.06m),
        ["MSFT"] = new(170m, 0.014m, 0.08m),
        ["AAPL"] = new(77m, 0.014m, 0.09m),
        ["NVDA"] = new(20m, 0.024m, 0.15m),
        ["WORLD"] = new(55m, 0.008m, 0.05m),
        ["EUGOV"] = new(50m, 0.001m, 0.015m),
        ["EUCORP"] = new(100m, 0.002m, 0.02m),
        ["BTC"] = new(9_000m, 0.030m, 0.20m),
        ["ETH"] = new(300m, 0.030m, 0.24m),
        ["XRP"] = new(0.3m, 0.020m, 0.25m),
        ["ADA"] = new(0.2m, 0.020m, 0.25m),
        ["CASH-EUR"] = new(1m, 0m, 0m),
    };

    private static readonly Series DollarInEuros = new(0.90m, 0m, 0.02m);

    // Every price walks through all earlier months, and an overview asks for thousands of them.
    private readonly ConcurrentDictionary<(string Name, DateOnly Date), decimal> known = new();

    public IReadOnlyList<DateOnly> ValuationDates => valuationDates;

    public decimal GetPrice(string instrumentId, DateOnly date) =>
        Prices.TryGetValue(instrumentId, out var series)
            ? Value(instrumentId, series, date)
            : throw new MissingMarketDataException(instrumentId, date);

    public decimal GetExchangeRate(string from, string to, DateOnly date) =>
        from == to ? 1m
        : (from, to) == ("USD", "EUR") ? Value("USD/EUR", DollarInEuros, date)
        : throw new MissingMarketDataException($"{from}/{to}", date);

    /// <summary>Cash is always worth its own amount, so there is nothing to invent.</summary>
    public bool IsInvented(string instrumentId) => instrumentId != "CASH-EUR";

    private decimal Value(string name, Series series, DateOnly date) =>
        known.GetOrAdd((name, date), _ => Calculate(name, series, date));

    private decimal Calculate(string name, Series series, DateOnly date)
    {
        if (!valuationDates.Contains(date))
        {
            throw new MissingMarketDataException(name, date);
        }

        var value = series.Start;
        for (var month = FirstMonth.AddMonths(1); month <= date; month = month.AddMonths(1))
        {
            value *= 1 + series.Trend + series.Swing * Luck(name, month);
        }

        return Math.Round(value, 4);
    }

    /// <summary>A number from -1 to 1 that looks random. A hash gives the same one on every computer.</summary>
    private static decimal Luck(string name, DateOnly month)
    {
        var key = $"{name} {month.ToString("yyyy-MM", CultureInfo.InvariantCulture)}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return BinaryPrimitives.ReadUInt32BigEndian(hash) / (decimal)uint.MaxValue * 2 - 1;
    }
}
