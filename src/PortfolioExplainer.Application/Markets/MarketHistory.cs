using PortfolioExplainer.Domain.Markets;

namespace PortfolioExplainer.Application.Markets;

public record MarketHistory(IReadOnlyList<Month> Months, IReadOnlyList<InstrumentHistory> Instruments);
