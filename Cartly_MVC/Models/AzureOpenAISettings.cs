namespace Cartly_MVC.Models;

// Paramètres de l'assistant, lus dans la section "AzureOpenAI" de la configuration.
// La clé (ApiKey) vient des User Secrets ou d'une variable d'environnement, jamais de appsettings.json.
public class AzureOpenAISettings
{
    public string Endpoint { get; set; } = string.Empty;
    public string Deployment { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;

    public bool IsConfigured =>
        Uri.TryCreate(Endpoint, UriKind.Absolute, out _)
        && !string.IsNullOrWhiteSpace(Deployment)
        && !string.IsNullOrWhiteSpace(ApiKey);
}
