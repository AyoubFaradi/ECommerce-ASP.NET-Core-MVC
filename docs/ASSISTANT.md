# Assistant IA

L'assistant répond aux clients connectés sur les produits, les prix et le fonctionnement de la boutique. Il utilise **Azure OpenAI**.

Sans configuration, il affiche « pas encore configuré » et ne répond pas. **Aucune réponse n'est simulée.**

## Fonctionnement

```
Fenêtre de discussion (_ChatWidget.cshtml, chat.js)
        |  fetch POST /Chat/Send, avec le jeton antiforgery
        v
ChatController          vérifie le rôle, la question et la limite de 10 questions par minute
        v
ChatService             retrouve la conversation du client
        v
AIChatService           ajoute les consignes et le catalogue lu dans SQL Server
        v
Azure OpenAI            rédige la réponse
        v
ChatService             enregistre la question et la réponse, puis retrouve les produits cités
        v
Réponse JSON            affichée par chat.js
```

| Question | Réponse | Fichier |
|---|---|---|
| Comment le navigateur parle-t-il au serveur ? | Avec `fetch`. Le contrôleur renvoie du JSON, sans recharger la page | `wwwroot/js/chat.js`, `Controllers/ChatController.cs` |
| Comment le service est-il injecté ? | `AddScoped<IAIChatService, AIChatService>()` | `Program.cs` |
| Comment l'API est-elle appelée ? | Avec `ChatClient.CompleteChatAsync`, du paquet officiel `Azure.AI.OpenAI` | `Services/AIChatService.cs` |
| Où sont les conversations ? | Dans `ChatConversations` et `ChatMessages` | `Services/ChatService.cs` |
| D'où viennent les produits ? | De `IProductRepository.GetCatalogAsync` : 60 produits visibles au maximum | `Repositories/ProductRepository.cs` |

## Éviter les informations inventées

1. L'IA reçoit le vrai catalogue et la consigne de n'utiliser que lui.
2. Elle cite un produit par sa référence, par exemple `[#12]`.
3. Le serveur recherche cette référence dans la base. Le nom, le prix et la photo de la carte affichée viennent de **SQL Server**. Une référence inconnue est ignorée.

Le texte rédigé par l'IA peut malgré tout contenir une erreur : la carte et la fiche du produit font foi.

## Sécurité et données

- La clé reste sur le serveur. Elle n'est ni dans le JavaScript, ni dans `appsettings.json`, ni dans Git.
- Un client ne peut lire, continuer ou supprimer que ses propres conversations.
- L'application n'ajoute ni nom, ni e-mail, ni commande à l'appel. Le texte écrit par le client est transmis à Azure.
- Le texte reçu est affiché avec `textContent` : du code HTML n'est jamais exécuté.
- Si Azure ne répond pas, le client voit un message clair, sa question reste dans le champ et rien n'est enregistré.

## Configuration

Il faut un abonnement Azure, une ressource **Azure OpenAI** et un modèle de discussion déployé. Les appels sont facturés par Azure.

Dans le portail Azure, notez l'adresse de la ressource (Endpoint), le nom du **déploiement** et une clé. Dans Visual Studio, faites un clic droit sur le projet `Cartly_MVC`, choisissez **Gérer les secrets de l'utilisateur**, puis ajoutez cette section à côté de celles qui existent :

```json
"AzureOpenAI": {
  "Endpoint": "https://VOTRE-RESSOURCE.openai.azure.com/",
  "Deployment": "NOM-DU-DEPLOIEMENT",
  "ApiKey": "VOTRE-CLE"
}
```

Sur un serveur, utilisez les variables d'environnement `AzureOpenAI__Endpoint`, `AzureOpenAI__Deployment` et `AzureOpenAI__ApiKey`.

Redémarrez l'application : le champ de question devient actif.

## En cas de problème

La cause exacte est écrite dans la console, sous `AIChatService`.

| Code | Cause probable |
|---|---|
| 401 | Clé incorrecte |
| 404 | Nom du déploiement ou adresse incorrects |
| 429 | Quota Azure atteint |
