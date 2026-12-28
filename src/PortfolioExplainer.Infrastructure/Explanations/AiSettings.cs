namespace PortfolioExplainer.Infrastructure.Explanations;

public class AiSettings
{
    /// <summary>"Template" for fixed sentences, or "Ollama" for a model on this computer.</summary>
    public string Provider { get; init; } = "Template";

    public Uri Endpoint { get; init; } = new("http://localhost:11434");

    public string Model { get; init; } = "";
}
