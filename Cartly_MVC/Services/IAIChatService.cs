using Cartly_MVC.Models;

namespace Cartly_MVC.Services;

// Contrat de l'assistant : le reste du site ne sait pas quel fournisseur d'IA répond.
public interface IAIChatService
{
    bool IsConfigured { get; }

    // Retourne la réponse de l'IA, ou null si elle est indisponible.
    Task<string?> GetReplyAsync(IEnumerable<ChatMessage> messages);
}
