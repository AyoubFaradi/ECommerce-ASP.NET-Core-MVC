using System.ComponentModel.DataAnnotations;

namespace Cartly_MVC.Models;

// Une discussion entre un client et l'assistant de la boutique.
public class ChatConversation
{
    public int ChatConversationId { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
