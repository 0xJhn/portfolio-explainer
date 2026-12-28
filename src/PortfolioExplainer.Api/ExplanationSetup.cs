using OllamaSharp;
using PortfolioExplainer.Explanation;

namespace PortfolioExplainer.Api;

public class AiSettings
{
    /// <summary>"Template" for fixed sentences, or "Ollama" for a model on this computer.</summary>
    public string Provider { get; init; } = "Template";

    public Uri Endpoint { get; init; } = new("http://localhost:11434");

    public string Model { get; init; } = "";
}

public static class ExplanationSetup
{
    /// <summary>Adds the explanation writer that the "Ai" section of the configuration asks for.</summary>
    public static IServiceCollection AddExplanations(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection("Ai").Get<AiSettings>() ?? new AiSettings();

        IExplanationGenerator generator = settings.Provider.ToLowerInvariant() switch
        {
            "template" => new TemplateExplanationGenerator(),
            "ollama" => new AiExplanationGenerator(new OllamaApiClient(settings.Endpoint, settings.Model), settings.Model),
            _ => throw new InvalidOperationException($"Unknown Ai:Provider '{settings.Provider}'. Use Template or Ollama."),
        };

        return services.AddSingleton(generator).AddSingleton<ExplanationService>();
    }
}
