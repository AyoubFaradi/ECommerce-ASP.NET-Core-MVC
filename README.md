# Cartly : application E-Commerce en ASP.NET Core MVC

Application web E-Commerce développée avec ASP.NET Core MVC, C#, Entity Framework Core et Microsoft SQL Server.

## Sommaire

1. [Présentation générale](#1-présentation-générale)
2. [Contexte et objectifs](#2-contexte-et-objectifs)
3. [Fonctionnalités de la boutique](#3-fonctionnalités-de-la-boutique)
4. [Espace client](#4-espace-client)
5. [Administration](#5-administration)
6. [Authentification et rôles](#6-authentification-et-rôles)
7. [Architecture ASP.NET Core MVC](#7-architecture-aspnet-core-mvc)
8. [Technologies utilisées](#8-technologies-utilisées)
9. [Structure des dossiers](#9-structure-des-dossiers)
10. [Base de données](#10-base-de-données)
11. [Prérequis](#11-prérequis)
12. [Chaîne de connexion](#12-chaîne-de-connexion)
13. [Packages NuGet](#13-packages-nuget)
14. [Création de la base et migrations](#14-création-de-la-base-et-migrations)
15. [Lancement dans Visual Studio](#15-lancement-dans-visual-studio)
16. [Comptes de démonstration](#16-comptes-de-démonstration)
17. [Tests et fonctionnement](#17-tests-et-fonctionnement)
18. [Limites et améliorations futures](#18-limites-et-améliorations-futures)

## 1. Présentation générale

Cartly est une boutique en ligne généraliste : high-tech, maison, mode, sport et bureau.

- Un **visiteur** consulte le catalogue.
- Un **client** remplit son panier, passe commande et suit son avancement.
- L'**équipe de la boutique** gère les produits, le stock et les commandes dans un espace d'administration.

## 2. Contexte et objectifs

Ce projet a été réalisé dans le cadre du « Projet pratique de formation .NET ». Il met en pratique les notions suivantes :

- appliquer l'architecture MVC avec des responsabilités bien séparées ;
- concevoir une base relationnelle avec Entity Framework Core et ses migrations ;
- protéger l'application avec ASP.NET Core Identity et des rôles ;
- garder un stock et des commandes cohérents grâce aux transactions ;
- écrire un code simple à lire et à expliquer.

## 3. Fonctionnalités de la boutique

Ces pages sont accessibles sans compte.

| Fonctionnalité | Détail |
|---|---|
| Accueil | Sélection de produits et accès aux catégories |
| Catalogue | Recherche, filtres (catégorie, marque, prix, disponibilité), tri et pagination |
| Fiche produit | Photo, description, prix, stock, avis et produits de la même catégorie |
| Compte | Inscription et connexion |
| Informations | Pages À propos et Contact, pages d'erreur en français |

## 4. Espace client

| Fonctionnalité | Détail |
|---|---|
| Panier | Conservé en base et retrouvé à la connexion suivante, quantités limitées au stock |
| Codes promo | Remise en pourcentage ou en montant fixe, avec dates de validité |
| Commande | Choix de l'adresse et du mode de paiement, récapitulatif, confirmation |
| Paiement | À la livraison ou en ligne (**simulé**, accepté ou refusé au choix) |
| Suivi | Historique, détail, avancement et facture imprimable |
| Annulation | Possible tant que la commande est « En attente » ou « Confirmée » |
| Favoris | Ajout et retrait de produits |
| Avis | Note de 1 à 5 et commentaire, réservés aux produits livrés |
| Compte | Profil, mot de passe et adresses |
| Assistant IA | Questions sur les produits et la boutique, historique des conversations. Nécessite Azure OpenAI : voir [docs/ASSISTANT.md](docs/ASSISTANT.md) |

Les prix sont affichés en dirhams (DH). La livraison coûte 59 DH. Elle est offerte dès 1 000 DH d'achat après remise. Ces valeurs se règlent dans la section `Store` de `appsettings.json`.

## 5. Administration

L'espace d'administration est disponible à l'adresse `/Admin`.

| Module | Actions | Rôles |
|---|---|---|
| Produits | Ajouter, modifier, activer, désactiver, supprimer, envoyer une photo | Admin, Manager |
| Stock | Enregistrer une entrée ou une sortie, voir l'historique et les alertes | Admin, Manager |
| Commandes | Filtrer, consulter, changer le statut | Admin, Manager |
| Tableau de bord | Chiffre d'affaires encaissé, commandes, clients, stock faible et ruptures | Admin |
| Catégories, marques, fournisseurs, promotions | Ajouter, modifier, supprimer | Admin |
| Paiements | Consulter et filtrer | Admin |
| Avis | Consulter et supprimer | Admin |
| Utilisateurs | Rechercher, changer le rôle, activer ou désactiver | Admin |

Un produit déjà commandé ne peut pas être supprimé, pour garder un historique juste. Il se désactive.

### Statuts d'une commande

```
En attente -> Confirmée -> En préparation -> Expédiée -> Livrée
```

Une commande peut être annulée avant son expédition. Ses articles sont alors remis en stock. Chaque changement de statut est enregistré avec sa date et son auteur.

## 6. Authentification et rôles

L'authentification utilise **ASP.NET Core Identity**.

| Rôle | Accès |
|---|---|
| **Admin** | Toute l'administration |
| **Manager** | Produits, stock et commandes |
| **Customer** | Panier, commandes, favoris, avis et adresses |

Un nouvel inscrit reçoit toujours le rôle Customer. Seul un administrateur peut changer un rôle.

Mesures de sécurité présentes dans le code :

- mots de passe hachés par Identity : 8 caractères minimum, avec une majuscule, une minuscule et un chiffre ;
- compte verrouillé 5 minutes après 5 échecs de connexion ;
- droits vérifiés côté serveur avec `[Authorize]`, pages publiques du compte ouvertes avec `[AllowAnonymous]` ;
- formulaires vérifiés dans le navigateur, puis toujours par le serveur ;
- jeton antiforgery vérifié sur chaque formulaire ;
- compte désactivé ou rôle modifié pris en compte en une minute au maximum ;
- photos envoyées contrôlées (JPG, PNG ou WebP, 2 Mo maximum) puis renommées ;
- un client ne peut consulter que ses propres commandes et adresses.

## 7. Architecture ASP.NET Core MVC

```
Navigateur -> Middlewares -> Contrôleur -> Service -> ApplicationDbContext -> SQL Server
                                 |
                                 +-> ViewModel -> Vue Razor -> HTML
```

| Couche | Dossier | Rôle |
|---|---|---|
| Modèle | `Models` | Entités enregistrées en base, comme `Product` ou `Order` |
| Vue | `Views` | Pages Razor : elles affichent les données |
| Contrôleur | `Controllers` | Reçoit la requête, vérifie le formulaire et choisit la vue |
| Service | `Services` | Règles métier : panier, commande, stock, paiement, promotions |
| ViewModel | `ViewModels` | Données d'une page et règles de validation |
| Repository | `Repositories` | Requêtes sur les produits, derrière l'interface `IProductRepository` |
| Middleware | `Middlewares` | Journalise chaque requête : adresse, code de réponse et durée |
| Données | `Data` | Configuration des tables et données initiales |

### Exemple : confirmer une commande

1. `OrdersController` reçoit le formulaire et le vérifie.
2. `OrderService` ouvre une transaction.
3. Le panier est vidé, puis la commande, ses lignes et son paiement sont créés.
4. `StockService` diminue le stock, seulement s'il est suffisant.
5. Si tout réussit, la transaction est validée. Sinon, rien n'est enregistré.

Ainsi, deux clients ne peuvent pas acheter le même dernier exemplaire.

`ProductService` passe par `IProductRepository` pour lire et enregistrer les produits. Les écrans de gestion les plus simples (catégories, marques, fournisseurs, promotions) utilisent directement le `DbContext`. Les diagrammes et les choix techniques sont dans [docs/CONCEPTION.md](docs/CONCEPTION.md).

## 8. Technologies utilisées

| Domaine | Technologies |
|---|---|
| Langage et framework | C#, .NET 10 (LTS), ASP.NET Core MVC |
| Accès aux données | Entity Framework Core 10 |
| Base de données | Microsoft SQL Server (LocalDB par défaut) |
| Authentification | ASP.NET Core Identity |
| Assistant | Azure OpenAI (facultatif) |
| Interface | Razor, HTML5, CSS3, Bootstrap 5, Bootstrap Icons, JavaScript natif, jQuery Validation (formulaires) |
| Outils | Visual Studio 2026, Git, GitHub |

## 9. Structure des dossiers

```
Cartly_Solution/
├── Cartly_Solution.sln             Solution Visual Studio
├── README.md
├── .gitignore
├── dotnet-tools.json               Version de l'outil dotnet-ef
├── docs/
│   ├── ASSISTANT.md                Fonctionnement et configuration de l'assistant
│   ├── CONCEPTION.md               Diagrammes et décisions techniques
│   ├── CREDITS.md                  Auteurs des photos
│   ├── MIGRATIONS.md               Guide des migrations
│   └── TESTS.md                    Plan et résultats des tests
└── Cartly_MVC/
    ├── Areas/Admin/
    │   ├── Controllers/            Contrôleurs de l'administration
    │   └── Views/                  Vues de l'administration
    ├── Controllers/                Contrôleurs de la boutique
    ├── Data/
    │   ├── ApplicationDbContext.cs Tables, relations et contraintes
    │   ├── DbInitializer.cs        Migrations, rôles et comptes
    │   └── DemoDataSeeder.cs       Catalogue et commandes de démonstration
    ├── Extensions/                 Méthodes utilitaires
    ├── Middlewares/                Journal des requêtes HTTP
    ├── Migrations/                 Historique du schéma de la base
    ├── Models/                     Entités et énumérations
    ├── Properties/                 Profils de lancement
    ├── Repositories/               Accès aux produits
    ├── Services/                   Règles métier
    ├── ViewComponents/             Compteur du panier et menu des catégories
    ├── ViewModels/                 Données et validation des pages
    ├── Views/                      Vues de la boutique
    ├── wwwroot/
    │   ├── css/ et js/             Styles et scripts du site
    │   ├── images/                 Photos des produits
    │   ├── lib/                    Bootstrap, Bootstrap Icons, jQuery
    │   └── uploads/                Photos envoyées depuis l'administration
    ├── appsettings.json            Configuration, sans mot de passe
    └── Program.cs                  Démarrage de l'application
```

## 10. Base de données

La base s'appelle `DB_Cartly`. Elle contient 26 tables, dont celles d'Identity et l'historique des migrations.

### Tables

| Groupe | Tables | Contenu |
|---|---|---|
| Comptes | `Users`, `Roles`, `UserRoles` | Utilisateurs et rôles |
| Identity | `UserClaims`, `UserLogins`, `UserTokens`, `RoleClaims` | Tables internes d'Identity |
| Catalogue | `Categories`, `Brands`, `Products`, `Suppliers`, `ProductSuppliers` | Produits et fournisseurs |
| Stock | `StockMovements` | Entrées et sorties |
| Client | `Addresses`, `Carts`, `CartItems`, `Favorites`, `Reviews` | Données du client |
| Vente | `Orders`, `OrderItems`, `OrderStatusHistories`, `Payments`, `Promotions` | Commandes, paiements et codes promo |
| Assistant | `ChatConversations`, `ChatMessages` | Conversations des clients avec l'assistant |
| Technique | `__EFMigrationsHistory` | Migrations déjà appliquées |

### Relations principales

| Relation | Type | Signification |
|---|---|---|
| `Users` et `Roles` | N-N, par `UserRoles` | L'application attribue un seul rôle par personne |
| `Categories` et `Products` | 1-N | Un produit appartient à une catégorie |
| `Brands` et `Products` | 1-N | Un produit appartient à une marque |
| `Products` et `Suppliers` | N-N, par `ProductSuppliers` | Un produit peut avoir plusieurs fournisseurs |
| `Products` et `StockMovements` | 1-N | Chaque variation de stock est tracée |
| `Users` et `Carts` | 1-1 | Un client a un seul panier |
| `Carts` et `CartItems` | 1-N | Un panier contient des articles |
| `Users` et `Orders` | 1-N | Un client passe plusieurs commandes |
| `Orders` et `OrderItems` | 1-N | Une commande contient des lignes |
| `Orders` et `Payments` | 1-N | Un paiement refusé peut être retenté |
| `Promotions` et `Orders` | 1-N, facultative | Une commande peut utiliser un code promo |
| `ChatConversations` et `ChatMessages` | 1-N | Une conversation contient des messages |
| `Users` et `Products` | N-N, par `Favorites` et `Reviews` | Favoris et avis |

### Règles garanties par la base

- E-mail, code promo et noms des catégories, marques et fournisseurs uniques.
- Prix supérieur à zéro, stock jamais négatif, note entre 1 et 5.
- Un seul avis par client et par produit.
- Montants stockés en `decimal(18,2)`.
- Suppression refusée pour une catégorie ou une marque utilisée, et pour un produit déjà commandé.

Le nom, le prix et l'adresse de livraison sont copiés dans la commande : l'historique reste juste même si le produit change ensuite.

## 11. Prérequis

- Windows 10 ou 11
- Visual Studio 2026 avec la charge de travail **Développement web et ASP.NET**
- SDK .NET 10 ou plus récent, avec le runtime ASP.NET Core 10
- SQL Server LocalDB, Express ou Developer
- Facultatif : SQL Server Management Studio (SSMS)

Dans **Visual Studio Installer**, vérifiez que **SQL Server Express LocalDB** est coché dans les composants individuels.

Pour vérifier l'installation :

```powershell
dotnet --list-sdks
sqllocaldb info
```

Si l'instance `MSSQLLocalDB` n'apparaît pas, créez-la :

```powershell
sqllocaldb create MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

## 12. Chaîne de connexion

Elle se trouve dans `Cartly_MVC/appsettings.json`. Elle utilise l'authentification Windows et ne contient aucun mot de passe :

```json
"DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=DB_Cartly;Trusted_Connection=True"
```

| Serveur | Modification à faire |
|---|---|
| LocalDB | Aucune |
| SQL Server Express | `Server=.\\SQLEXPRESS` et ajout de `;TrustServerCertificate=True` |

Si votre chaîne contient un mot de passe, placez-la dans les secrets de l'utilisateur, jamais dans `appsettings.json`.

## 13. Packages NuGet

Visual Studio restaure les packages à l'ouverture de la solution. En ligne de commande :

```powershell
dotnet restore
dotnet tool restore
```

| Package | Rôle |
|---|---|
| `Microsoft.EntityFrameworkCore.SqlServer` | Accès à SQL Server |
| `Microsoft.EntityFrameworkCore.Tools` | Commandes de migration dans Visual Studio |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | Comptes et rôles |

La seconde commande installe `dotnet-ef`, l'outil de migration en ligne de commande.

## 14. Création de la base et migrations

**L'application crée la base et applique les migrations manquantes à chaque démarrage.** Vous pouvez aussi le faire vous-même.

| Action | Console du Gestionnaire de package | Ligne de commande |
|---|---|---|
| Créer ou mettre à jour la base | `Update-Database` | `dotnet ef database update --project Cartly_MVC` |
| Ajouter une migration | `Add-Migration NomDuChangement` | `dotnet ef migrations add NomDuChangement --project Cartly_MVC` |

Dans Visual Studio, la console s'ouvre avec **Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package**.

Pour voir les tables, connectez-vous à `(localdb)\MSSQLLocalDB` avec l'authentification Windows, depuis SSMS ou l'**Explorateur d'objets SQL Server** de Visual Studio.

La sauvegarde, l'annulation et la remise à zéro sont expliquées dans [docs/MIGRATIONS.md](docs/MIGRATIONS.md).

## 15. Lancement dans Visual Studio

1. Choisissez **Cloner un dépôt** et collez l'adresse du projet :

   ```
   https://github.com/AyoubFaradi/Cartly.git
   ```

2. Ouvrez `Cartly_Solution.sln`.
3. Faites un clic droit sur `Cartly_MVC`, puis **Définir en tant que projet de démarrage**.
4. Définissez les mots de passe de démonstration ([section 16](#16-comptes-de-démonstration)).
5. Appuyez sur **F5**.

En ligne de commande, depuis la racine de la solution :

```powershell
dotnet run --project Cartly_MVC --launch-profile http
```

Le site est alors disponible sur http://localhost:5192.

En environnement de développement, le premier démarrage ajoute 20 produits, 3 codes promo et 12 commandes fictives.

## 16. Comptes de démonstration

| Rôle | E-mail | Secret à définir |
|---|---|---|
| Admin | `admin@cartly.test` | `DemoAccounts:AdminPassword` |
| Manager | `gestion@cartly.test` | `DemoAccounts:ManagerPassword` |
| Customer | `client@cartly.test` | `DemoAccounts:CustomerPassword` |

**Les mots de passe ne sont pas dans ce dépôt.** Choisissez les vôtres avant le premier lancement.

Dans Visual Studio, faites un clic droit sur `Cartly_MVC`, puis **Gérer les secrets de l'utilisateur**, et collez ce contenu avec vos valeurs :

```json
{
  "DemoAccounts:AdminPassword": "VOTRE_MOT_DE_PASSE",
  "DemoAccounts:ManagerPassword": "VOTRE_MOT_DE_PASSE",
  "DemoAccounts:CustomerPassword": "VOTRE_MOT_DE_PASSE"
}
```

En ligne de commande, répétez cette commande pour chaque secret :

```powershell
dotnet user-secrets set "DemoAccounts:AdminPassword" "VOTRE_MOT_DE_PASSE" --project Cartly_MVC
```

À savoir :

- Sans mot de passe défini, le compte n'est pas créé. Les 12 commandes fictives dépendent du compte client.
- Ces valeurs servent uniquement à **créer** les comptes. Pour changer ensuite un mot de passe, utilisez la page **Mon profil**.

## 17. Tests et fonctionnement

Un script externe a envoyé de vraies requêtes à l'application, puis contrôlé le résultat dans SQL Server. Les **85 vérifications** ont réussi, dont :

- les 10 scénarios du cahier des charges ;
- les droits d'accès de chaque rôle ;
- le calcul des remises, de la livraison et des totaux ;
- 4 clients qui commandent en même temps le dernier exemplaire : une seule commande est acceptée ;
- l'annulation d'une commande, qui restitue le stock une seule fois.

Le plan et les résultats sont dans [docs/TESTS.md](docs/TESTS.md).

### Vérifier le projet soi-même

1. Connectez-vous avec le compte client et ajoutez un produit au panier.
2. Appliquez le code `BIENVENUE10`, puis confirmez la commande.
3. Déconnectez-vous et ouvrez `/Admin` avec le compte administrateur.
4. Faites avancer la commande jusqu'à « Livrée ».
5. Revenez sur le compte client : vous pouvez maintenant donner un avis sur le produit.

## 18. Limites et améliorations futures

### Limites connues

- Le paiement en ligne est une simulation.
- Aucun e-mail n'est envoyé : ni confirmation d'adresse, ni mot de passe oublié.
- La facture s'enregistre en PDF avec la fonction d'impression du navigateur.
- Le stock est suivi par produit, sans taille ni couleur.
- Le dépôt ne contient pas de projet de tests automatisés.

### Améliorations futures

- Envoi d'e-mails : confirmation, mot de passe oublié, suivi de commande.
- Intégration d'un prestataire de paiement en mode test.
- Variantes de produits (taille, couleur).
- Projet de tests automatisés avec xUnit.
- Suivi de livraison avec un transporteur.

---

Projet réalisé par **AyoubFaradi**.
