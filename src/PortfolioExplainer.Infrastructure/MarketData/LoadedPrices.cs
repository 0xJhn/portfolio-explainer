using PortfolioExplainer.Application.Markets;
using PortfolioExplainer.Domain.Markets;

namespace PortfolioExplainer.Infrastructure.MarketData;

public record LoadedPrices(IPriceSource Source, PriceOrigin Origin);
