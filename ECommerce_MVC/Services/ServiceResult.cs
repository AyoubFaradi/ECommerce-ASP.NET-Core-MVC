namespace ECommerce_MVC.Services;

// Réponse d'une opération métier : réussie ou refusée, avec un message pour l'utilisateur.
public class ServiceResult
{
    public bool Success { get; private set; }
    public string Message { get; private set; } = string.Empty;

    // Identifiant de l'élément créé (ex. : numéro de commande).
    public int Id { get; private set; }

    public static ServiceResult Ok(string message, int id = 0) =>
        new() { Success = true, Message = message, Id = id };

    public static ServiceResult Fail(string message) =>
        new() { Success = false, Message = message };
}
