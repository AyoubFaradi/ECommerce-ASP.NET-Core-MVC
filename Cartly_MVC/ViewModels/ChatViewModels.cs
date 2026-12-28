using System.ComponentModel.DataAnnotations;

namespace Cartly_MVC.ViewModels;

// Question envoyée par la fenêtre de discussion.
public class ChatQuestionViewModel
{
    // Vide pour commencer une nouvelle conversation.
    public int? ConversationId { get; set; }

    [Required(ErrorMessage = "Écrivez votre question.")]
    [StringLength(500, ErrorMessage = "La question ne peut pas dépasser {1} caractères.")]
    public string Message { get; set; } = string.Empty;
}

// Réponse renvoyée en JSON au navigateur.
public class ChatReplyViewModel
{
    public int ConversationId { get; set; }
    public ChatMessageViewModel Message { get; set; } = new();
}

public class ChatMessageViewModel
{
    public bool IsAssistant { get; set; }
    public string Text { get; set; } = string.Empty;
    public List<ChatProductViewModel> Products { get; set; } = [];
}

// Produit recommandé : toutes ces valeurs viennent de la base, pas de l'IA.
public class ChatProductViewModel
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Price { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public bool IsInStock { get; set; }
}

public class ChatConversationViewModel
{
    public int ConversationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
}
