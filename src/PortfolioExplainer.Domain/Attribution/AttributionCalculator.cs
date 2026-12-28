using PortfolioExplainer.Domain.Markets;
using PortfolioExplainer.Domain.Portfolios;

namespace PortfolioExplainer.Domain.Attribution;

/// <summary>
/// Splits a portfolio's return into what each holding contributed.
/// Assumes nothing was bought, sold, deposited or withdrawn during the period.
/// </summary>
public class AttributionCalculator(IPriceSource prices) : IAttributionCalculator
{
    public AttributionReport Calculate(ClientPortfolio portfolio, DateOnly startDate, DateOnly endDate)
    {
        if (endDate <= startDate)
        {
            throw new ArgumentException("The end date must be after the start date.", nameof(endDate));
        }

        var movements = portfolio.Holdings.Select(h => Measure(h, portfolio.BaseCurrency, startDate, endDate)).ToList();
        var startValue = movements.Sum(m => m.StartValue);
        var endValue = movements.Sum(m => m.EndValue);

        if (startValue <= 0)
        {
            throw new InvalidOperationException("A return needs a portfolio with a positive start value.");
        }

        var contributions = movements
            .Select(m => new HoldingContribution(
                m.Holding.Instrument.Id,
                m.Holding.Instrument.Name,
                m.Holding.Instrument.AssetClass,
                m.StartValue,
                m.EndValue,
                m.EndValue - m.StartValue,
                m.StartValue == 0 ? 0 : (m.EndValue - m.StartValue) / m.StartValue * 100,
                (m.EndValue - m.StartValue) / startValue * 100,
                m.PriceEffect,
                m.CurrencyEffect))
            .OrderBy(c => c.Change)
            .ToList();

        return new AttributionReport(
            portfolio.ClientId,
            portfolio.ClientName,
            portfolio.BaseCurrency,
            startDate,
            endDate,
            startValue,
            endValue,
            endValue - startValue,
            (endValue - startValue) / startValue * 100,
            contributions);
    }

    private Movement Measure(Holding holding, string baseCurrency, DateOnly startDate, DateOnly endDate)
    {
        var startPrice = prices.GetPrice(holding.Instrument.Id, startDate);
        var endPrice = prices.GetPrice(holding.Instrument.Id, endDate);
        var startRate = prices.GetExchangeRate(holding.Instrument.Currency, baseCurrency, startDate);
        var endRate = prices.GetExchangeRate(holding.Instrument.Currency, baseCurrency, endDate);

        // Price moves at the old rate, then the rate moves at the new price, so the two add up exactly.
        return new Movement(
            holding,
            holding.Quantity * startPrice * startRate,
            holding.Quantity * endPrice * endRate,
            holding.Quantity * (endPrice - startPrice) * startRate,
            holding.Quantity * endPrice * (endRate - startRate));
    }

    private record Movement(
        Holding Holding, decimal StartValue, decimal EndValue, decimal PriceEffect, decimal CurrencyEffect);
}
