using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text;
using Azure.AI.OpenAI;
using Cartly_MVC.Models;
using Cartly_MVC.Repositories;
using Microsoft.Extensions.Options;
using OpenAIChat = OpenAI.Chat;

namespace Cartly_MVC.Services;

// Appelle Azure OpenAI en lui donnant les vraies données de la boutique.
public class AIChatService : IAIChatService
{
    private const int MaxCatalogProducts = 60;

    private readonly IProductRepository _products;
    private readonly StoreSettings _store;
    private readonly AzureOpenAISettings _settings;
    private readonly ILogger<AIChatService> _logger;

    public AIChatService(
        IProductRepository products,
        IOptions<StoreSettings> store,
        IOptions<AzureOpenAISettings> settings,
        ILogger<AIChatService> logger)
    {
        _products = products;
        _store = store.Value;
        _settings = settings.Value;
        _logger = logger;
    }

    public bool IsConfigured => _settings.IsConfigured;

    public async Task<string?> GetReplyAsync(IEnumerable<ChatMessage> messages)
    {
        if (!IsConfigured)
        {
            return null;
        }

        // 1. Consignes et catalogue, puis les messages de la conversation.
        List<OpenAIChat.ChatMessage> prompt = [new OpenAIChat.SystemChatMessage(await BuildInstructionsAsync())];
        foreach (ChatMessage message in messages)
        {
            prompt.Add(message.Role == ChatRole.User
                ? new OpenAIChat.UserChatMessage(message.Content)
                : new OpenAIChat.AssistantChatMessage(message.Content));
        }

        // 2. Appel de l'API. Une panne d'Azure ne doit jamais bloquer la boutique.
        try
        {
            OpenAIChat.ChatCompletion completion = await CreateClient().CompleteChatAsync(prompt);
            string reply = string.Concat(completion.Content.Select(part => part.Text)).Trim();
            return reply.Length == 0 ? null : reply;
        }
        catch (Exception exception) when (exception
            is ClientResultException or HttpRequestException or TaskCanceledException or AggregateException)
        {
            // Le message du client n'est pas écrit dans le journal.
            _logger.LogError(exception, "Azure OpenAI n'a pas répondu.");
            return null;
        }
    }

    private OpenAIChat.ChatClient CreateClient()
    {
        var options = new AzureOpenAIClientOptions
        {
            NetworkTimeout = TimeSpan.FromSeconds(30),
            RetryPolicy = new ClientRetryPolicy(maxRetries: 1)
        };
        var client = new AzureOpenAIClient(new Uri(_settings.Endpoint), new ApiKeyCredential(_settings.ApiKey), options);
        return client.GetChatClient(_settings.Deployment);
    }

    private async Task<string> BuildInstructionsAsync()
    {
        List<Product> products = await _products.GetCatalogAsync(MaxCatalogProducts);

        var text = new StringBuilder();
        text.AppendLine($"""
            Tu es l'assistant de {_store.Name}, une boutique en ligne de démonstration. Réponds en français, simplement, en 80 mots au maximum, sans mise en forme Markdown.
            Règles :
            - Utilise uniquement les informations ci-dessous. N'invente jamais un produit, un prix, un stock, une promotion ou une commande.
            - Quand tu recommandes un produit, écris sa référence juste après son nom, par exemple [#12]. Recommande 3 produits au maximum.
            - Si l'information n'est pas ci-dessous, dis que tu ne la connais pas.
            - Tu n'as pas accès aux commandes ni aux comptes. Pour une commande, dirige le client vers « Mes commandes » dans le menu Compte.
            - Si la question ne concerne pas la boutique, rappelle poliment ton rôle.

            Fonctionnement :
            - Livraison : {_store.ShippingCost:C}, offerte dès {_store.FreeShippingThreshold:C} d'achat après remise.
            - Paiement à la livraison, ou en ligne en simulation (aucun argent n'est débité).
            - Une commande peut être annulée par le client tant qu'elle est « En attente » ou « Confirmée ».
            - Un avis est possible après la livraison du produit.
            - Les codes promo en cours sont affichés sur la page d'accueil et se saisissent dans le panier.

            Catalogue (référence | nom | marque | catégorie | prix | stock | description) :
            """);

        foreach (Product product in products)
        {
            string stock = product.StockQuantity > 0 ? "en stock" : "en rupture";
            text.AppendLine($"[#{product.ProductId}] | {product.Name} | {product.Brand.Name} | {product.Category.Name} | {product.Price:C} | {stock} | {product.ShortDescription}");
        }
        return text.ToString();
    }
}
