using System.ComponentModel.DataAnnotations;

namespace Cartly_MVC.Models;

public class ChatMessage
{
    public int ChatMessageId { get; set; }

    public int ChatConversationId { get; set; }
    public ChatConversation Conversation { get; set; } = null!;

    public ChatRole Role { get; set; }

    [MaxLength(4000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

// Auteur du message.
public enum ChatRole
{
    User,
    Assistant
}
