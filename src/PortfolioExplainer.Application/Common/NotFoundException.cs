namespace PortfolioExplainer.Application.Common;

/// <summary>Something that was asked for does not exist. The message is shown to the reader.</summary>
public class NotFoundException(string message) : Exception(message);
