using Cartly_MVC.Models;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Data;

// Catalogue et commandes fictifs, ajoutés uniquement en développement et si la base est vide.
public static class DemoDataSeeder
{
    private const string Author = "Données de démonstration";

    public static async Task SeedAsync(ApplicationDbContext context, string? customerEmail)
    {
        if (!await context.Products.AnyAsync())
        {
            AddCatalog(context);
            AddPromotions(context);
            await context.SaveChangesAsync();
        }

        ApplicationUser? customer = await context.Users.FirstOrDefaultAsync(u => u.Email == customerEmail);
        if (customer != null && !await context.Orders.AnyAsync())
        {
            await AddOrdersAsync(context, customer);
            await context.SaveChangesAsync();
        }
    }

    private static void AddCatalog(ApplicationDbContext context)
    {
        var tech = new Category { Name = "High-tech", Description = "Son, image et objets connectés" };
        var home = new Category { Name = "Maison", Description = "Cuisine, lumière et décoration" };
        var fashion = new Category { Name = "Mode", Description = "Sacs, chaussures et accessoires" };
        var sport = new Category { Name = "Sport", Description = "Entraînement et plein air" };
        var office = new Category { Name = "Bureau", Description = "Papeterie et espace de travail" };

        var nordlys = new Brand { Name = "Nordlys" };
        var atelier = new Brand { Name = "Atelier Brume" };
        var volta = new Brand { Name = "Voltari" };
        var piste = new Brand { Name = "Grande Piste" };
        var papier = new Brand { Name = "Papier Sud" };

        var supplierTech = new Supplier { Name = "Distri-Tech", Email = "contact@distritech.example", Phone = "+33 1 00 00 00 01", Address = "12 rue des Ateliers, Lyon" };
        var supplierHome = new Supplier { Name = "Maison & Co", Email = "ventes@maisonco.example", Phone = "+33 1 00 00 00 02", Address = "4 quai du Port, Nantes" };
        var supplierSport = new Supplier { Name = "Sport Diffusion", Email = "pro@sportdiffusion.example", Phone = "+33 1 00 00 00 03", Address = "28 avenue du Stade, Lille" };

        // Ajoute un produit avec son stock initial. Les plus anciens sont ajoutés en premier.
        int daysAgo = 200;
        void Add(Category category, Brand brand, Supplier supplier, string image, string name,
            decimal price, int stock, string shortDescription, string description)
        {
            DateTime createdAt = DateTime.Today.AddDays(-daysAgo);
            daysAgo -= 1;

            context.Products.Add(new Product
            {
                Category = category,
                Brand = brand,
                Name = name,
                Price = price,
                StockQuantity = stock,
                ShortDescription = shortDescription,
                Description = description,
                ImageUrl = $"/images/products/{image}.jpg",
                CreatedAt = createdAt,
                ProductSuppliers = [new ProductSupplier { Supplier = supplier, SupplierReference = "REF-" + image.ToUpperInvariant() }],
                StockMovements = stock == 0 ? [] :
                [
                    new StockMovement { Type = StockMovementType.In, Quantity = stock, Reason = "Stock initial", CreatedBy = Author, CreatedAt = createdAt, Supplier = supplier }
                ]
            });
        }

        Add(tech, volta, supplierTech, "casque", "Casque audio Pulse", 1299.00m, 40, "Casque sans fil à réduction de bruit.", "Un casque circum-aural confortable pour les longs trajets. Réduction de bruit active, 30 heures d'autonomie et étui rigide fourni.");
        Add(tech, volta, supplierTech, "enceinte", "Enceinte portable Écho", 690.00m, 35, "Petite enceinte Bluetooth étanche.", "Un son équilibré dans un format qui tient dans la main. Résiste aux éclaboussures et fonctionne 12 heures sans recharge.");
        Add(tech, nordlys, supplierTech, "montre", "Montre connectée Cadran", 1790.00m, 18, "Suivi d'activité et notifications.", "Suivi du sommeil, du rythme cardiaque et de vos séances. Écran lisible en plein soleil et bracelet interchangeable.");
        Add(tech, nordlys, supplierTech, "camera", "Appareil photo compact Focale", 3490.00m, 9, "Compact numérique à objectif lumineux.", "Un compact simple à prendre en main, avec un objectif lumineux pour les photos d'intérieur et un écran orientable.");
        Add(home, nordlys, supplierHome, "lampe", "Lampe de table Lueur", 545.00m, 28, "Lampe à intensité réglable.", "Une lumière douce pour le salon ou la table de nuit. Variateur tactile à trois niveaux et ampoule LED fournie.");
        Add(home, atelier, supplierHome, "mug", "Mug en grès Matin", 169.00m, 80, "Mug émaillé à la main, 30 cl.", "Chaque mug est émaillé à la main, avec de légères variations de couleur. Compatible lave-vaisselle et micro-ondes.");
        Add(home, atelier, supplierHome, "plante", "Cache-pot Terra", 240.00m, 45, "Cache-pot en terre cuite, 18 cm.", "Un cache-pot sobre en terre cuite, avec soucoupe assortie. La plante n'est pas fournie.");
        Add(home, volta, supplierHome, "bouilloire", "Bouilloire Vapeur 1,2 L", 499.00m, 22, "Bouilloire électrique à arrêt automatique.", "Une bouilloire compacte de 1,2 litre avec arrêt automatique, filtre anticalcaire amovible et socle rotatif.");
        Add(home, atelier, supplierHome, "coussin", "Coussin en lin Dune", 320.00m, 30, "Coussin déhoussable, 45 × 45 cm.", "Housse en lin lavé, douce et résistante. Garnissage fourni, fermeture invisible.");
        Add(fashion, atelier, supplierHome, "sac", "Sac à dos Escale", 890.00m, 26, "Sac à dos 20 L avec poche ordinateur.", "Toile épaisse déperlante, poche matelassée pour ordinateur 15 pouces et bretelles rembourrées.");
        Add(fashion, piste, supplierSport, "basket", "Baskets Foulée", 990.00m, 24, "Baskets légères pour tous les jours.", "Une semelle souple et une tige respirante pour marcher toute la journée.");
        Add(fashion, nordlys, supplierHome, "lunettes", "Lunettes de soleil Rivage", 590.00m, 33, "Verres polarisés, protection UV400.", "Monture légère et verres polarisés. Livrées avec un étui souple.");
        Add(fashion, atelier, supplierHome, "casquette", "Casquette Horizon", 275.00m, 5, "Casquette en coton réglable.", "Coton épais, visière courbée et fermeture métallique réglable à l'arrière.");
        Add(sport, piste, supplierSport, "gourde", "Gourde isotherme Source", 299.00m, 60, "Garde le froid 24 h, 75 cl.", "Double paroi en acier inoxydable : 24 heures au froid, 12 heures au chaud. Bouchon étanche.");
        Add(sport, piste, supplierSport, "ballon", "Ballon de football Match", 349.00m, 38, "Ballon taille 5, coutures renforcées.", "Un ballon d'entraînement à la trajectoire régulière, adapté aux terrains en herbe et synthétiques.");
        Add(sport, piste, supplierSport, "haltere", "Haltères réglables Socle", 1190.00m, 4, "Paire d'haltères de 2 à 10 kg.", "Changez de charge en quelques secondes. Livrés par paire avec leur support de rangement.");
        Add(sport, volta, supplierSport, "tapis", "Tapis de yoga Calme", 390.00m, 0, "Tapis antidérapant, 6 mm.", "Une épaisseur de 6 mm pour protéger les articulations et une surface qui accroche. Sangle de transport fournie.");
        Add(office, papier, supplierHome, "carnet", "Carnet Marge", 145.00m, 90, "Carnet pointillé A5, 192 pages.", "Papier épais qui ne laisse pas traverser l'encre, reliure à plat et marque-page.");
        Add(office, papier, supplierHome, "stylo", "Stylo plume Ligne", 420.00m, 3, "Stylo plume rechargeable, pointe fine.", "Corps en aluminium brossé et plume en acier. Livré avec un convertisseur et deux cartouches.");
        Add(office, volta, supplierTech, "clavier", "Clavier sans fil Touche", 790.00m, 21, "Clavier compact silencieux.", "Clavier AZERTY compact aux touches silencieuses. Se connecte à trois appareils et se recharge en USB-C.");
    }

    private static void AddPromotions(ApplicationDbContext context)
    {
        DateTime today = DateTime.Today;
        context.Promotions.AddRange(
            new Promotion { Code = "BIENVENUE10", DiscountType = DiscountType.Percentage, DiscountValue = 10, StartDate = today.AddMonths(-7), EndDate = today.AddMonths(6) },
            new Promotion { Code = "MOINS150", DiscountType = DiscountType.FixedAmount, DiscountValue = 150, StartDate = today.AddDays(-5), EndDate = today.AddMonths(1) },
            new Promotion { Code = "ETE2025", DiscountType = DiscountType.Percentage, DiscountValue = 20, StartDate = new DateTime(2025, 6, 1), EndDate = new DateTime(2025, 8, 31) });
    }

    private static async Task AddOrdersAsync(ApplicationDbContext context, ApplicationUser customer)
    {
        List<Product> products = await context.Products.OrderBy(p => p.ProductId).ToListAsync();
        var address = new Address
        {
            User = customer,
            Street = "8 rue des Tilleuls",
            PostalCode = "31000",
            City = "Toulouse",
            Country = "France",
            IsDefault = true
        };
        context.Addresses.Add(address);

        // (nombre de jours écoulés, statut, positions des produits dans le catalogue)
        AddOrder(155, OrderStatus.Delivered, 0, 5);
        AddOrder(128, OrderStatus.Delivered, 4, 8);
        AddOrder(118, OrderStatus.Delivered, 9);
        AddOrder(92, OrderStatus.Delivered, 2, 13);
        AddOrder(80, OrderStatus.Cancelled, 3);
        AddOrder(63, OrderStatus.Delivered, 10, 13);
        AddOrder(51, OrderStatus.Delivered, 1, 17);
        AddOrder(33, OrderStatus.Delivered, 3);
        AddOrder(20, OrderStatus.Delivered, 0, 19);
        AddOrder(9, OrderStatus.Delivered, 7, 5, 6);
        AddOrder(3, OrderStatus.Shipped, 11);
        AddOrder(1, OrderStatus.Pending, 14, 13);

        AddReview(0, 5, "Très confortable, la réduction de bruit est efficace dans le train.");
        AddReview(5, 4, "Belle couleur, un peu plus petit que prévu.");
        AddReview(9, 5, "Solide et bien pensé, l'ordinateur est bien protégé.");
        AddReview(13, 4, "L'eau reste fraîche toute la journée.");

        void AddOrder(int daysAgo, OrderStatus status, params int[] productIndexes)
        {
            DateTime date = DateTime.Now.AddDays(-daysAgo);
            bool isDelivered = status == OrderStatus.Delivered;
            bool isCancelled = status == OrderStatus.Cancelled;

            var order = new Order
            {
                User = customer,
                Address = address,
                ShippingAddress = address.FullAddress,
                OrderDate = date,
                Status = status,
                Items = productIndexes.Select(index => new OrderItem
                {
                    Product = products[index],
                    ProductName = products[index].Name,
                    UnitPrice = products[index].Price,
                    Quantity = 1,
                    LineTotal = products[index].Price
                }).ToList(),
                StatusHistory = [new OrderStatusHistory { Status = OrderStatus.Pending, ChangedAt = date, ChangedBy = Author }]
            };
            order.Subtotal = order.Items.Sum(i => i.LineTotal);
            order.ShippingCost = order.Subtotal >= 1000 ? 0 : 59m;
            order.Total = order.Subtotal + order.ShippingCost;

            DateTime lastChange = status == OrderStatus.Pending ? date : date.AddDays(2);
            if (status != OrderStatus.Pending)
            {
                order.StatusHistory.Add(new OrderStatusHistory { Status = status, ChangedAt = lastChange, ChangedBy = Author });
            }

            order.Payments.Add(new Payment
            {
                Method = PaymentMethod.CashOnDelivery,
                Amount = order.Total,
                CreatedAt = date,
                PaidAt = isDelivered ? lastChange : null,
                Status = isDelivered ? PaymentStatus.Paid : isCancelled ? PaymentStatus.Cancelled : PaymentStatus.Pending
            });

            foreach (OrderItem item in order.Items.Where(_ => !isCancelled))
            {
                item.Product.StockQuantity -= item.Quantity;
                item.Product.StockMovements.Add(new StockMovement
                {
                    Type = StockMovementType.Out,
                    Quantity = item.Quantity,
                    Reason = "Commande de démonstration",
                    CreatedAt = date,
                    CreatedBy = Author
                });
            }
            context.Orders.Add(order);
        }

        void AddReview(int productIndex, int rating, string comment)
        {
            context.Reviews.Add(new Review { User = customer, Product = products[productIndex], Rating = rating, Comment = comment });
        }
    }
}
