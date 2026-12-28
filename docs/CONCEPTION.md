# Dossier de conception

## 1. Cas d'utilisation

```mermaid
flowchart LR
    V([Visiteur]) --> A1[Consulter le catalogue]
    V --> A2[Créer un compte ou se connecter]
    C([Client]) --> A1
    C --> B1[Gérer son panier]
    C --> B2[Passer et suivre une commande]
    C --> B3[Gérer profil, adresses et favoris]
    C --> B4[Donner un avis]
    M([Gestionnaire]) --> G1[Gérer les produits]
    M --> G2[Gérer le stock]
    M --> G3[Traiter les commandes]
    AD([Administrateur]) --> G1
    AD --> G2
    AD --> G3
    AD --> D1[Gérer catégories, marques, fournisseurs et promotions]
    AD --> D2[Gérer les utilisateurs et les rôles]
    AD --> D3[Consulter les statistiques et les paiements]
```

## 2. Modèle logique de données

```mermaid
erDiagram
    Roles ||--o{ UserRoles : contient
    Users ||--o{ UserRoles : possede
    Users ||--o{ Addresses : enregistre
    Users ||--o| Carts : possede
    Users ||--o{ Orders : passe
    Users ||--o{ Reviews : ecrit
    Users ||--o{ Favorites : aime
    Categories ||--o{ Products : regroupe
    Brands ||--o{ Products : fabrique
    Products ||--o{ ProductSuppliers : est_fourni
    Suppliers ||--o{ ProductSuppliers : fournit
    Suppliers |o--o{ StockMovements : livre
    Products ||--o{ StockMovements : trace
    Products ||--o{ CartItems : apparait
    Products ||--o{ OrderItems : apparait
    Products ||--o{ Reviews : recoit
    Products ||--o{ Favorites : est_aime
    Carts ||--o{ CartItems : contient
    Promotions |o--o{ Carts : reduit
    Promotions |o--o{ Orders : reduit
    Addresses |o--o{ Orders : livre
    Orders ||--|{ OrderItems : contient
    Orders ||--o{ Payments : est_payee
    Orders ||--o{ OrderStatusHistories : trace

    Users {
        string Id PK
        string FirstName
        string LastName
        string Email UK
        string PasswordHash
        bool IsActive
    }
    Products {
        int ProductId PK
        int CategoryId FK
        int BrandId FK
        string Name
        decimal Price
        int StockQuantity
        bool IsActive
    }
    Orders {
        int OrderId PK
        string UserId FK
        int AddressId FK
        int PromotionId FK
        string Status
        decimal Subtotal
        decimal Discount
        decimal ShippingCost
        decimal Total
    }
    OrderItems {
        int OrderItemId PK
        int OrderId FK
        int ProductId FK
        string ProductName
        decimal UnitPrice
        int Quantity
        decimal LineTotal
    }
    Payments {
        int PaymentId PK
        int OrderId FK
        string Method
        string Status
        decimal Amount
        string TransactionReference
    }
```

## 3. Correspondance avec ASP.NET Core Identity

Le cahier des charges propose les tables `Roles` et `Users`. Identity les fournit déjà : elles sont renommées et complétées, sans créer de doublon.

| Cahier des charges | Application | Remarque |
|---|---|---|
| `Roles` | `Roles` (`IdentityRole`) | Admin, Manager, Customer |
| `Users` | `Users` (`ApplicationUser`) | Identity gère `Email` et `PasswordHash` ; le projet ajoute `FirstName`, `LastName`, `IsActive`, `CreatedAt` |
| `Users.RoleId` | `UserRoles` | Identity relie rôles et utilisateurs par une table N-N ; l'application attribue un seul rôle par personne |
| - | `UserClaims`, `UserLogins`, `UserTokens`, `RoleClaims` | Tables internes d'Identity, non utilisées directement |

Les autres tables du cahier des charges sont présentes sous le même nom. Deux tables sont ajoutées :

- **`OrderStatusHistories`** : le cahier des charges demande d'enregistrer chaque changement de statut.
- **`StockMovements`** : garde la trace des entrées et des sorties de stock.

## 4. Classes principales

```mermaid
classDiagram
    OrdersController --> OrderService
    OrdersController --> PaymentService
    CartController --> CartService
    ProductsController --> ProductService
    ProductsController --> ReviewService
    OrderService --> CartService
    OrderService --> StockService
    CartService --> PromotionService
    ProductService --> ImageService
    ProductService --> IProductRepository
    ProductRepository ..|> IProductRepository
    ProductRepository --> ApplicationDbContext
    ChatController --> ChatService
    ChatService --> IAIChatService
    ChatService --> ApplicationDbContext
    AIChatService ..|> IAIChatService
    AIChatService --> IProductRepository
    OrderService --> ApplicationDbContext
    StockService --> ApplicationDbContext
    class OrderService {
        +CreateFromCartAsync()
        +ChangeStatusAsync()
        +CancelByCustomerAsync()
    }
    class CartService {
        +GetCartAsync()
        +AddAsync()
        +UpdateQuantityAsync()
        +RemoveAsync()
        +ApplyPromotionAsync()
    }
    class StockService {
        +IncreaseAsync()
        +DecreaseAsync()
        +RecordManualMovementAsync()
    }
    class PaymentService {
        +FindPayableOrderAsync()
        +SimulateAsync()
    }
```

## 5. Séquence : confirmer une commande

```mermaid
sequenceDiagram
    actor Client
    participant C as OrdersController
    participant S as OrderService
    participant St as StockService
    participant BD as SQL Server
    Client->>C: Confirmer la commande
    C->>S: CreateFromCartAsync
    S->>BD: Début de transaction
    S->>BD: Lire le panier et l'adresse
    S->>BD: Vider le panier
    S->>BD: Créer commande, lignes et paiement
    loop Chaque produit
        S->>St: DecreaseAsync
        St->>BD: UPDATE si le stock est suffisant
    end
    alt Stock suffisant
        S->>BD: Valider la transaction
        S-->>C: Succès
    else Stock insuffisant
        S->>BD: Annuler la transaction
        S-->>C: Refus avec message
    end
    C-->>Client: Page de confirmation ou panier
```

## 6. Statuts d'une commande

```mermaid
stateDiagram-v2
    [*] --> EnAttente
    EnAttente --> Confirmee
    EnAttente --> Annulee
    Confirmee --> EnPreparation
    Confirmee --> Annulee
    EnPreparation --> Expediee
    EnPreparation --> Annulee
    Expediee --> Livree
    Livree --> [*]
    Annulee --> [*]
```

Le client peut annuler tant que la commande est « En attente » ou « Confirmée ».

## 7. Où se trouvent les règles de gestion

| Règle | Emplacement |
|---|---|
| RG-01 E-mail unique | Option `RequireUniqueEmail` et index unique |
| RG-02 Une catégorie par produit | Clé étrangère `Products.CategoryId` |
| RG-03 Prix et quantité positifs | ViewModels, `CartService` et contraintes `CHECK` |
| RG-04 Quantité limitée au stock | `CartService` et `StockService.DecreaseAsync` |
| RG-05, RG-07 Prix et total de ligne conservés | `OrderService.BuildOrder` |
| RG-06 Total de la commande | `CartService.CalculateTotals` |
| RG-08 Un seul client par commande | Clé étrangère `Orders.UserId` |
| RG-09 Avis réservé aux produits livrés | `ReviewService.CanReviewAsync` |
| RG-10 Commande et stock atomiques | Transaction dans `OrderService.CreateFromCartAsync` |
| RG-11 Stock restitué après annulation | `OrderService.RestoreStockAsync` |
| RG-12 Administration protégée | `[Authorize]` sur `AdminBaseController` |

## 8. Décisions techniques

| Décision | Raison |
|---|---|
| **.NET 10** | Version à support long terme, conforme à l'exigence « .NET 8 ou supérieur » |
| **Une seule application web** | Plus simple à comprendre qu'un découpage en plusieurs projets |
| **Services sans interface** | Une seule implémentation existe : une interface ajouterait du code sans utilité ici. Exception : `IAIChatService`, car le fournisseur d'IA est extérieur au projet et peut changer |
| **Repository pour les produits seulement** | Les requêtes du catalogue sont les plus longues : elles sont séparées des règles métier. Ailleurs, `DbContext` suffit, car il joue déjà ce rôle |
| **Middleware de journalisation placé en premier** | Il mesure la durée totale et voit le code de réponse final, même pour une page 404 |
| **Stock modifié par `UPDATE ... WHERE StockQuantity >= quantité`** | SQL Server vérifie et modifie en une seule opération : deux clients ne peuvent pas acheter le dernier exemplaire |
| **Prix, nom et adresse copiés dans la commande** | L'historique reste juste même si le produit ou l'adresse change |
| **Suppressions limitées (`Restrict`)** | Les commandes sont des traces commerciales ; un produit déjà vendu se désactive |
| **Énumérations stockées en texte** | Les statuts sont lisibles directement dans SSMS |
| **Panier réservé aux clients connectés** | Le panier est conservé en base et retrouvé à la connexion suivante |
| **Chiffre d'affaires = paiements au statut « Payé »** | Exclut les commandes non payées, annulées ou remboursées |
| **Livraison à 59 DH, offerte dès 1 000 DH après remise** | Règle simple, modifiable dans `appsettings.json` |
| **Devise en dirhams (DH)** | Modifiable dans `appsettings.json` avec `Store:Currency` |
