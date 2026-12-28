namespace PortfolioExplainer.Application.Common;

/// <param name="errors">Messages for the reader, by field name.</param>
public class InvalidInputException(IDictionary<string, string[]> errors) : Exception("The input is not valid.")
{
    public IDictionary<string, string[]> Errors => errors;
}
