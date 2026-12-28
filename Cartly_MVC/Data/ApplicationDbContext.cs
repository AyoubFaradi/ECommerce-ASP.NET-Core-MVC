using Cartly_MVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductSupplier> ProductSuppliers => Set<ProductSupplier>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Tous les montants : decimal(18,2), jamais float.
        builder.Properties<decimal>().HavePrecision(18, 2);

        // Les énumérations sont stockées en texte, plus lisible dans SSMS.
        builder.Properties<OrderStatus>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<PaymentMethod>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<PaymentStatus>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<DiscountType>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<StockMovementType>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<ChatRole>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureIdentityTables(builder);
        ConfigureCatalog(builder);
        ConfigureCustomerData(builder);
        ConfigureOrders(builder);
        ConfigureChat(builder);
    }

    // Les tables d'Identity prennent les noms du cahier des charges (Users, Roles...).
    private static void ConfigureIdentityTables(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(user =>
        {
            user.ToTable("Users");
            user.HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
        });
        builder.Entity<IdentityRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
    }

    private static void ConfigureCatalog(ModelBuilder builder)
    {
        builder.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        builder.Entity<Brand>().HasIndex(b => b.Name).IsUnique();
        builder.Entity<Supplier>().HasIndex(s => s.Name).IsUnique();
        builder.Entity<Promotion>().HasIndex(p => p.Code).IsUnique();

        builder.Entity<Product>(product =>
        {
            product.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Products_Price", "[Price] > 0");
                table.HasCheckConstraint("CK_Products_Stock", "[StockQuantity] >= 0");
            });
            product.HasIndex(p => p.Name);

            // Restrict : impossible de supprimer une catégorie ou une marque encore utilisée.
            product.HasOne(p => p.Category).WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
            product.HasOne(p => p.Brand).WithMany(b => b.Products)
                .HasForeignKey(p => p.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProductSupplier>().HasKey(ps => new { ps.ProductId, ps.SupplierId });

        builder.Entity<StockMovement>(movement =>
        {
            movement.HasIndex(m => m.CreatedAt);
            movement.HasOne(m => m.Supplier).WithMany()
                .HasForeignKey(m => m.SupplierId).OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureCustomerData(ModelBuilder builder)
    {
        builder.Entity<Cart>(cart =>
        {
            cart.HasIndex(c => c.UserId).IsUnique();
            cart.HasOne(c => c.User).WithOne(u => u.Cart).HasForeignKey<Cart>(c => c.UserId);
            cart.HasOne(c => c.Promotion).WithMany()
                .HasForeignKey(c => c.PromotionId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CartItem>(item =>
        {
            item.ToTable(table => table.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0"));
            item.HasIndex(i => new { i.CartId, i.ProductId }).IsUnique();
        });

        builder.Entity<Favorite>().HasKey(f => new { f.UserId, f.ProductId });

        builder.Entity<Review>(review =>
        {
            review.ToTable(table => table.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
            // Un seul avis par client et par produit.
            review.HasIndex(r => new { r.UserId, r.ProductId }).IsUnique();
        });
    }

    private static void ConfigureOrders(ModelBuilder builder)
    {
        builder.Entity<Order>(order =>
        {
            order.HasIndex(o => o.OrderDate);
            order.HasIndex(o => o.Status);

            // Restrict : une commande est une trace commerciale, on ne la perd pas.
            order.HasOne(o => o.User).WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
            order.HasOne(o => o.Address).WithMany()
                .HasForeignKey(o => o.AddressId).OnDelete(DeleteBehavior.SetNull);
            order.HasOne(o => o.Promotion).WithMany()
                .HasForeignKey(o => o.PromotionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<OrderItem>(item =>
        {
            item.ToTable(table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
                table.HasCheckConstraint("CK_OrderItems_UnitPrice", "[UnitPrice] > 0");
            });
            item.HasOne(i => i.Product).WithMany(p => p.OrderItems)
                .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureChat(ModelBuilder builder)
    {
        // Un client a plusieurs conversations, une conversation a plusieurs messages (One-to-Many).
        // Cascade : supprimer une conversation supprime ses messages.
        builder.Entity<ChatConversation>()
            .HasOne(c => c.User).WithMany(u => u.ChatConversations)
            .HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ChatMessage>()
            .HasOne(m => m.Conversation).WithMany(c => c.Messages)
            .HasForeignKey(m => m.ChatConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}
