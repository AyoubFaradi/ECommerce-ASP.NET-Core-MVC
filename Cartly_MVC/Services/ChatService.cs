using System.Text.RegularExpressions;
using Cartly_MVC.Data;
using Cartly_MVC.Models;
using Cartly_MVC.Repositories;
using Cartly_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Services;

// Enregistre les conversations des clients et prépare leur affichage.
// Chaque requête filtre sur UserId : un client ne voit que ses propres conversations.
public partial class ChatService
{
    private const int MaxMessagesSent = 10;
    private const int MaxTitleLength = 60;
    private const int MaxReplyLength = 4000;

    private readonly ApplicationDbContext _context;
    private readonly IProductRepository _products;
    private readonly IAIChatService _assistant;

    public ChatService(ApplicationDbContext context, IProductRepository products, IAIChatService assistant)
    {
        _context = context;
        _products = products;
        _assistant = assistant;
    }

    public async Task<bool> ExistsAsync(int conversationId, string userId)
    {
        return await _context.ChatConversations
            .AnyAsync(c => c.ChatConversationId == conversationId && c.UserId == userId);
    }

    // Retourne null si l'assistant est indisponible : dans ce cas, rien n'est enregistré.
    public async Task<ChatReplyViewModel?> SendAsync(string userId, int? conversationId, string text)
    {
        ChatConversation conversation;
        if (conversationId == null)
        {
            string title = text.Length <= MaxTitleLength ? text : text[..MaxTitleLength] + "…";
            conversation = new ChatConversation { UserId = userId, Title = title };
            _context.ChatConversations.Add(conversation);
        }
        else
        {
            // Les derniers messages suffisent pour que l'IA suive la discussion.
            conversation = await _context.ChatConversations
                .Include(c => c.Messages.OrderByDescending(m => m.ChatMessageId).Take(MaxMessagesSent))
                .FirstAsync(c => c.ChatConversationId == conversationId && c.UserId == userId);
        }

        var question = new ChatMessage { Role = ChatRole.User, Content = text };
        List<ChatMessage> messages = [.. conversation.Messages.OrderBy(m => m.ChatMessageId), question];

        string? reply = await _assistant.GetReplyAsync(messages);
        if (reply == null)
        {
            return null;
        }

        var answer = new ChatMessage
        {
            Role = ChatRole.Assistant,
            Content = reply.Length <= MaxReplyLength ? reply : reply[..MaxReplyLength]
        };
        // Deux enregistrements : la question reçoit toujours un numéro plus petit que la réponse.
        conversation.Messages.Add(question);
        await _context.SaveChangesAsync();
        conversation.Messages.Add(answer);
        await _context.SaveChangesAsync();

        return new ChatReplyViewModel
        {
            ConversationId = conversation.ChatConversationId,
            Message = (await ToViewModelsAsync([answer])).Single()
        };
    }

    public async Task<List<ChatConversationViewModel>> GetConversationsAsync(string userId)
    {
        List<ChatConversation> conversations = await _context.ChatConversations.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .Take(20)
            .ToListAsync();

        return conversations.Select(c => new ChatConversationViewModel
        {
            ConversationId = c.ChatConversationId,
            Title = c.Title,
            Date = c.CreatedAt.ToString("g")
        }).ToList();
    }

    public async Task<List<ChatMessageViewModel>> GetMessagesAsync(int conversationId, string userId)
    {
        List<ChatMessage> messages = await _context.ChatMessages.AsNoTracking()
            .Where(m => m.ChatConversationId == conversationId && m.Conversation.UserId == userId)
            .OrderBy(m => m.ChatMessageId)
            .ToListAsync();

        return await ToViewModelsAsync(messages);
    }

    public async Task DeleteAsync(int conversationId, string userId)
    {
        // Les messages sont supprimés en cascade par la base.
        await _context.ChatConversations
            .Where(c => c.ChatConversationId == conversationId && c.UserId == userId)
            .ExecuteDeleteAsync();
    }

    // Remplace les références [#12] écrites par l'IA par les vrais produits de la base.
    // Une référence inconnue est simplement retirée : elle ne devient jamais un produit affiché.
    private async Task<List<ChatMessageViewModel>> ToViewModelsAsync(List<ChatMessage> messages)
    {
        List<int> allIds = messages.SelectMany(GetProductIds).Distinct().ToList();
        Dictionary<int, ProductCardViewModel> products =
            (await _products.GetByIdsAsync(allIds)).ToDictionary(p => p.ProductId);

        return messages.Select(message => new ChatMessageViewModel
        {
            IsAssistant = message.Role == ChatRole.Assistant,
            Text = message.Role == ChatRole.Assistant
                ? ProductReference().Replace(message.Content, string.Empty)
                : message.Content,
            Products = GetProductIds(message).Where(products.ContainsKey).Select(id => new ChatProductViewModel
            {
                ProductId = id,
                Name = products[id].Name,
                Price = products[id].Price.ToString("C"),
                ImageUrl = products[id].ImageUrl,
                IsInStock = products[id].StockQuantity > 0
            }).ToList()
        }).ToList();
    }

    private static List<int> GetProductIds(ChatMessage message)
    {
        return message.Role != ChatRole.Assistant
            ? []
            : ProductReference().Matches(message.Content).Select(m => int.Parse(m.Groups[1].Value)).Distinct().ToList();
    }

    // Exemple reconnu : " [#12]".
    [GeneratedRegex(@"\s*\[#(\d{1,9})\]")]
    private static partial Regex ProductReference();
}
