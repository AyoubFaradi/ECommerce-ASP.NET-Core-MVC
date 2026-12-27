using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

public class Product
{
    public int ProductId { get; set; }

    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string ShortDescription { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    // Modifié uniquement par StockService et OrderService, pour garder la trace des mouvements.
    public int StockQuantity { get; set; }

    // En dessous ou à égalité de ce seuil, le produit apparaît en « stock faible ».
    public int LowStockThreshold { get; set; } = 5;

    [MaxLength(250)]
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;

    public ICollection<ProductSupplier> ProductSuppliers { get; set; } = new List<ProductSupplier>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
