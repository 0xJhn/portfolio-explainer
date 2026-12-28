namespace PortfolioExplainer.Application.Reports;

/// <summary>How a whole portfolio did in one month.</summary>
/// <param name="Month">For example "2026-11".</param>
public record MonthResult(string Month, decimal StartValue, decimal EndValue, decimal ReturnPercent);
